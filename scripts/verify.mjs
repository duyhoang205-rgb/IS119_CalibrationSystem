// End-to-end HTTP checks against an isolated SQL Express database; no npm dependencies.
// Usage: dotnet build; node scripts/verify.mjs
import assert from 'node:assert/strict';
import { spawn, execFileSync } from 'node:child_process';
import { once } from 'node:events';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import fs from 'node:fs';
import net from 'node:net';
import os from 'node:os';
import { randomUUID } from 'node:crypto';
import { inflateRawSync } from 'node:zlib';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const database = 'IS119_Smoke_' + Date.now() + '_' + randomUUID().slice(0, 8);
const sqlServer = process.env.IS119_SQL_SERVER || '.\\SQLEXPRESS';
const socket = net.createServer(); socket.listen(0, '127.0.0.1'); await once(socket, 'listening');
const port = socket.address().port; await new Promise(resolve => socket.close(resolve));
const base = `http://127.0.0.1:${port}`;
let child, smtpServer, logs = '', checks = 0;
const smtpSockets = new Set();
const uploads = new Set();
function sql(query, db = database) {
  // -u applies reliably to output files; stdout's console code page can change while dotnet runs.
  const output = path.join(os.tmpdir(), 'IS119-sql-' + randomUUID() + '.txt');
  try {
    execFileSync('sqlcmd', ['-S', sqlServer, '-d', db, '-E', '-C', '-b', '-u', '-h', '-1', '-W', '-w', '200', '-o', output, '-Q', 'SET NOCOUNT ON; ' + query],
      { windowsHide: true, maxBuffer: 4 * 1024 * 1024 });
    return fs.readFileSync(output, 'utf16le').replace(/^\uFEFF/, '').trim();
  } finally { fs.rmSync(output, { force: true }); }
}
function pass(name) { checks++; console.log('PASS: ' + name); }
const delay = ms => new Promise(resolve => setTimeout(resolve, ms));
async function stop() {
  if (child && child.exitCode === null) { const exited = once(child, 'exit'); child.kill(); await Promise.race([exited, delay(5000)]); }
}
async function start(overrides = {}) {
  child = spawn('dotnet', [path.join(root, 'bin/Debug/net8.0/IS119_CalibrationSystem.dll'), '--urls', base], {
    cwd: root, windowsHide: true, env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development',
      ConnectionStrings__DefaultConnection: `Server=${sqlServer};Database=${database};Trusted_Connection=True;TrustServerCertificate=True`,
      SeedData__Enabled: 'true', CanhBao__Enabled: 'false', Smtp__Enabled: 'false',
      'Logging__LogLevel__Microsoft.EntityFrameworkCore': 'Warning', ...overrides },
    stdio: ['ignore', 'pipe', 'pipe']
  });
  child.stdout.on('data', data => { logs += data; }); child.stderr.on('data', data => { logs += data; });
  for (let i = 0; i < 90; i++) {
    if (child.exitCode !== null) throw Error('Application exited during startup.\n' + logs.slice(-5000));
    try { if ((await fetch(base + '/Account/Login', { redirect: 'manual' })).status === 200) return; } catch { }
    await delay(500);
  }
  throw Error('Application did not become ready.\n' + logs.slice(-5000));
}
function decode(text) {
  return text.replace(/&#x([0-9a-f]+);/gi, (_, code) => String.fromCodePoint(parseInt(code, 16)))
    .replace(/&#(\d+);/g, (_, code) => String.fromCodePoint(Number(code)))
    .replaceAll('&quot;', '"').replaceAll('&amp;', '&').replaceAll('&#x27;', "'");
}
class Browser {
  cookies = new Map();
  async request(url, options = {}) {
    const headers = new Headers(options.headers);
    if (this.cookies.size) headers.set('Cookie', [...this.cookies].map(([key, value]) => key + '=' + value).join('; '));
    const response = await fetch(new URL(url, base), { ...options, headers, redirect: 'manual' });
    for (const value of response.headers.getSetCookie()) {
      const pair = value.split(';')[0], index = pair.indexOf('=');
      this.cookies.set(pair.slice(0, index), pair.slice(index + 1));
    }
    const bytes = Buffer.from(await response.arrayBuffer());
    return { status: response.status, headers: response.headers, bytes, text: decode(bytes.toString('utf8')), location: response.headers.get('location') || '' };
  }
  async get(url) { return this.request(url); }
  async post(url, fields, formUrl, file) {
    const page = await this.get(formUrl || url);
    assert.equal(page.status, 200, 'GET form ' + (formUrl || url));
    const token = page.text.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)?.[1];
    assert.ok(token, 'CSRF token exists on ' + (formUrl || url));
    const body = file ? new FormData() : new URLSearchParams();
    body.append('__RequestVerificationToken', token);
    for (const [key, value] of Object.entries(fields)) for (const item of Array.isArray(value) ? value : [value]) body.append(key, String(item));
    if (file) body.append('TepPdf', new Blob([file.bytes], { type: 'application/pdf' }), file.name);
    return this.request(url, { method: 'POST', body });
  }
  async login(email) {
    this.cookies.clear();
    const response = await this.post('/Account/Login', { Email: email, Password: 'Demo@123456', RememberMe: 'false' });
    assert.equal(response.status, 302, 'Login ' + email + ': ' + response.text.slice(-1000));
    assert.ok(!response.location.includes('AccessDenied'));
    pass('login ' + email);
  }
}
function redirected(response, name) {
  assert.equal(response.status, 302, name + ': ' + response.text.replace(/<[^>]+>/g, ' ').slice(-1200)); pass(name);
}
function rejected(response, content, name) {
  assert.equal(response.status, 200, name); assert.ok(response.text.includes(content), name + ': expected ' + content); pass(name);
}
function unzipEntry(zip, entryName) {
  for (let at = 0; at + 46 <= zip.length; at++) {
    if (zip.readUInt32LE(at) !== 0x02014b50) continue;
    const length = zip.readUInt16LE(at + 28), extra = zip.readUInt16LE(at + 30), comment = zip.readUInt16LE(at + 32);
    const name = zip.subarray(at + 46, at + 46 + length).toString();
    if (name === entryName) {
      const local = zip.readUInt32LE(at + 42), size = zip.readUInt32LE(at + 20), method = zip.readUInt16LE(at + 10);
      const start = local + 30 + zip.readUInt16LE(local + 26) + zip.readUInt16LE(local + 28);
      const bytes = zip.subarray(start, start + size); return (method === 8 ? inflateRawSync(bytes) : bytes).toString();
    }
    at += 45 + length + extra + comment;
  }
  throw Error('Missing XLSX entry ' + entryName);
}
function date(days = 0) { const value = new Date(); value.setDate(value.getDate() + days); return `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}`; }

try {
  console.log('Isolated test database: ' + database);
  await start();
  const counts = () => sql("SELECT SUM(n) FROM (SELECT COUNT(*) n FROM DONVI UNION ALL SELECT COUNT(*) FROM NHACUNGCAP UNION ALL SELECT COUNT(*) FROM NHANVIEN UNION ALL SELECT COUNT(*) FROM THIETBI UNION ALL SELECT COUNT(*) FROM CHUANDO UNION ALL SELECT COUNT(*) FROM CHUKYHIEUCHUAN UNION ALL SELECT COUNT(*) FROM LICHHIEUCHUAN UNION ALL SELECT COUNT(*) FROM KETQUA UNION ALL SELECT COUNT(*) FROM SUDUNGCHUAN UNION ALL SELECT COUNT(*) FROM CHUNGCHI UNION ALL SELECT COUNT(*) FROM CANHBAO) t;");
  const firstCount = counts(); assert.ok(Number(firstCount) >= 100); await stop(); await start();
  assert.equal(counts(), firstCount); pass('seed >= 100 rows; restart is idempotent');
  const anonymous = new Browser(), admin = new Browser(), ktv = new Browser(), viewer = new Browser();
  let response = await anonymous.get('/Dashboard'); assert.equal(response.status, 302); assert.ok(response.location.includes('/Account/Login')); pass('anonymous is redirected to login');
  await admin.login('admin@example.com'); await ktv.login('ktv@example.com'); await viewer.login('user@example.com');
  for (const route of ['Dashboard', 'DonVi', 'NhaCungCap', 'NhanVien', 'ChuanDo', 'ThietBi', 'ChuKy', 'LichHieuChuan', 'KetQua', 'ChungChi', 'CanhBao', 'TaiKhoan', 'NhatKy']) {
    response = await admin.get('/' + route); assert.equal(response.status, 200, route); pass('admin GET /' + route);
  }
  for (const route of ['DonVi/Create', 'NhaCungCap/Create', 'NhanVien/Create', 'ChuanDo/Create', 'ThietBi/Create', 'ChuKy/Create', 'LichHieuChuan/Create', 'KetQua/Create', 'ChungChi/Create', 'CanhBao/Create', 'TaiKhoan/Create']) {
    assert.equal((await admin.get('/' + route)).status, 200, route); pass('create form /' + route);
  }
  for (const route of ['TaiKhoan', 'NhatKy', 'DonVi', 'ChuKy', 'LichHieuChuan', 'KetQua', 'CanhBao', 'ThietBi/Create']) {
    response = await viewer.get('/' + route); assert.equal(response.status, 302); assert.ok(response.location.includes('AccessDenied')); pass('viewer denied /' + route);
  }
  assert.ok((await ktv.get('/TaiKhoan')).location.includes('AccessDenied')); assert.equal((await ktv.get('/ChuanDo/Create')).status, 200); pass('KTV permissions');
  assert.equal((await viewer.get('/ThietBi/Details/TB001')).status, 200);
  assert.ok((await viewer.get('/ThietBi/Details/TB002')).location.includes('AccessDenied'));
  assert.ok((await viewer.get('/ChungChi/Details/CC001')).location.includes('AccessDenied'));
  assert.equal((await viewer.get('/ChungChi/Details/CC005')).status, 200); pass('unit isolation for devices and certificates');
  response = await viewer.get('/Dashboard/Data'); const ownData = JSON.parse(response.text);
  assert.equal(ownData.soThietBi, 4); pass('dashboard unit isolation');
  response = await admin.get('/ThietBi/QrImage/TB001'); assert.equal(response.status, 200); assert.equal(response.bytes.subarray(1, 4).toString(), 'PNG'); pass('QR PNG generation');
  response = await admin.get('/ThietBi/TraCuu?ma=IS119-TB001'); assert.equal(response.status, 302); assert.ok(response.location.endsWith('/TB001')); pass('QR lookup');
  response = await admin.get('/ThietBi/TraCuu?ma=' + encodeURIComponent(base + '/ThietBi/TraCuu?ma=IS119-TB001'));
  assert.ok(response.location.endsWith('/TB001')); pass('QR full URL lookup');
  assert.equal((await admin.get('/ThietBi/InNhan?ids=TB001&ids=TB002')).status, 200); pass('QR print labels');
  response = await admin.get('/ThietBi/XuatExcel'); assert.equal(response.status, 200);
  assert.ok(response.headers.get('content-type').includes('spreadsheetml'));
  assert.equal((unzipEntry(response.bytes, 'xl/worksheets/sheet1.xml').match(/<(?:\w+:)?row\b/g) || []).length, 17); pass('Excel workbook contains all 16 devices');
  response = await admin.request('/ThietBi/ThanhLy', { method: 'POST', body: new URLSearchParams({ id: 'TB001' }) }); assert.equal(response.status, 400); pass('CSRF protection');
  const unit = { MaDV: 'SMKDV', TenDV: 'Đơn vị kiểm thử', NguoiPhuTrach: 'Nguyễn Văn An', SDT: '0901234567', Email: 'smoke@example.com', DiaChi: 'TP. Hồ Chí Minh' };
  const supplier = { MaNCC: 'SMKNCC', TenNCC: 'Nhà cung cấp kiểm thử', SDT: '0901234568', Email: 'supplier@example.com', DiaChi: 'Hà Nội', TrangThai: 'Hoạt động' };
  const employee = { MaNV: 'SMKNV', HoTen: 'Trần Minh Khoa', ChucVu: 'Kỹ thuật viên', Email: 'employee@example.com' };
  const standard = { MaChuan: 'SMKCD', TenChuan: 'Chuẩn kiểm thử', PhamViDo: '0 - 100', NgayHetHanHL: date(365), TrangThai: 'Khả dụng', MaNCC: 'SMKNCC' };
  for (const [route, form, key] of [['DonVi', unit, 'MaDV'], ['NhaCungCap', supplier, 'MaNCC'], ['NhanVien', employee, 'MaNV'], ['ChuanDo', standard, 'MaChuan']]) {
    redirected(await admin.post('/' + route + '/Create', form), 'create ' + route);
    redirected(await admin.post('/' + route + '/Edit/' + form[key], form), 'edit ' + route);
  }
  const equipment = { MaTB: 'SMKTB', TenTB: 'Cân kiểm thử', Model: 'SMOKE-MODEL-8', SoSerial: 'SMOKE-SERIAL-8', TrangThai: 'Đang sử dụng', MaDV: 'SMKDV', MaNCC: 'SMKNCC' };
  redirected(await admin.post('/ThietBi/Create', equipment), 'create device with Model binding');
  response = await admin.get('/ThietBi/Details/SMKTB'); assert.ok(response.text.includes(equipment.Model)); pass('device Model bound correctly');
  redirected(await admin.post('/ThietBi/Edit/SMKTB', { ...equipment, TenTB: 'Cân kiểm thử cập nhật' }), 'edit device');
  const cycle = { MaTB: 'SMKTB', LoaiCongViec: 'Kiểm định', ChuKy: '6' };
  redirected(await admin.post('/ChuKy/Create', cycle), 'create composite cycle');
  redirected(await admin.post('/ChuKy/Edit', { ...cycle, ChuKy: '12' }, '/ChuKy/Edit?maTB=SMKTB&loaiCongViec=' + encodeURIComponent('Kiểm định')), 'edit composite cycle');
  const schedule = { MaLich: 'SMKL1', MaTB: 'SMKTB', LoaiCongViec: 'Hiệu chuẩn', ChuKy: '12', NgayDuKien: date(1), MaNV: 'NV002', MaNCC_ThueNgoai: '' };
  rejected(await admin.post('/LichHieuChuan/Create', { ...schedule, MaNCC_ThueNgoai: 'NCC001' }), 'Chỉ chọn một', 'reject two performers');
  rejected(await admin.post('/LichHieuChuan/Create', { ...schedule, MaNV: '' }), 'Chỉ chọn một', 'reject no performer');
  rejected(await admin.post('/LichHieuChuan/Create', { ...schedule, MaNV: 'NV001' }), 'phải là kỹ thuật viên', 'reject non-technician');
  rejected(await admin.post('/LichHieuChuan/Create', { ...schedule, NgayDuKien: date(-1) }), 'không được ở quá khứ', 'reject past schedule');
  redirected(await admin.post('/LichHieuChuan/Create', schedule), 'create schedule + missing cycle atomically');
  assert.equal(JSON.parse((await admin.get('/LichHieuChuan/ChuKy?maTB=SMKTB&loaiCongViec=' + encodeURIComponent('Hiệu chuẩn'))).text).chuKy, 12); pass('auto cycle persisted');
  rejected(await admin.post('/LichHieuChuan/Create', { ...schedule, MaLich: 'SMKDUP' }), 'đã có lịch', 'reject duplicate schedule');
  redirected(await admin.post('/LichHieuChuan/Edit/SMKL1', schedule), 'edit schedule');
  redirected(await admin.post('/LichHieuChuan/Create', { ...schedule, MaLich: 'SMKL2', NgayDuKien: date(2), MaNV: '', MaNCC_ThueNgoai: 'NCC001' }), 'outsource schedule');
  const result = { MaKQ: 'SMKKQ1', MaLich: 'SMKL1', NgayThucHien: date(), GiaTriDo: '100.125', SaiSo: '-0.1', GioiHanSaiSo: '0.5', MaChuans: ['CD001', 'CD002'], GhiChu: 'Kiểm thử chuẩn', KetLuan: 'Không đạt' };
  rejected(await admin.post('/KetQua/Create', { ...result, MaChuans: ['CD007'] }), 'hết hạn hoặc không khả dụng', 'reject expired standard');
  rejected(await admin.post('/KetQua/Create', { ...result, MaChuans: ['CD008'] }), 'hết hạn hoặc không khả dụng', 'reject inactive standard');
  redirected(await ktv.post('/KetQua/Create', result), 'KTV records passing result');
  response = await admin.get('/KetQua/Details/SMKKQ1'); assert.ok(response.text.includes('bg-success')); assert.ok(response.text.includes('CD002')); pass('automatic pass and both standards persisted');
  redirected(await admin.post('/KetQua/Edit/SMKKQ1', { ...result, SaiSo: '0.2' }), 'edit result before certification');
  redirected(await admin.post('/KetQua/Create', { ...result, MaKQ: 'SMKKQ2', MaLich: 'SMKL2', SaiSo: '2', KetLuan: 'Đạt' }), 'record failing result');
  response = await admin.get('/KetQua/Details/SMKKQ2'); assert.ok(response.text.includes('bg-danger')); pass('server ignores forged pass conclusion');
  const pdf = (await admin.get('/ChungChi/Tep/CC001')).bytes; assert.equal(pdf.subarray(0, 5).toString(), '%PDF-');
  const certificate = { SoChungChi: 'SMKCC1', MaKQ: 'SMKKQ1', NgayCap: date(), HieuLucThang: '12' };
  rejected(await admin.post('/ChungChi/Create', { ...certificate, MaKQ: 'SMKKQ2' }, null, { name: 'failed.pdf', bytes: pdf }), 'Chỉ cấp chứng chỉ', 'reject certificate for failed result');
  rejected(await admin.post('/ChungChi/Create', certificate, null, { name: 'bad.txt', bytes: pdf }), 'Chỉ chấp nhận tệp PDF', 'reject non-PDF extension');
  rejected(await admin.post('/ChungChi/Create', certificate, null, { name: 'fake.pdf', bytes: Buffer.from('this is not a PDF') }), 'chữ ký PDF', 'reject forged PDF contents');
  rejected(await admin.post('/ChungChi/Create', certificate, null, { name: 'large.pdf', bytes: Buffer.concat([Buffer.from('%PDF-'), Buffer.alloc(5 * 1024 * 1024)]) }), '5 MB', 'reject PDF > 5 MB');
  rejected(await admin.post('/ChungChi/Create', { ...certificate, HieuLucThang: '13' }, null, { name: 'long.pdf', bytes: pdf }), 'không được dài hơn chu kỳ', 'reject excessive validity');
  redirected(await admin.post('/ChungChi/Create', certificate, null, { name: 'valid.pdf', bytes: pdf }), 'issue certificate with valid PDF');
  const stored = sql("SELECT TepDinhKem FROM CHUNGCHI WHERE SoChungChi='SMKCC1';"); uploads.add(stored);
  response = await admin.get('/ChungChi/Details/SMKCC1'); assert.equal(response.status, 200);
  for (const text of ['SMKKQ1', 'SMKL1', 'SMKTB', 'CD001', 'CD002', 'Phạm Hữu Nhân']) assert.ok(response.text.includes(text), 'Trace ' + text);
  pass('full certificate traceability');
  assert.equal((await admin.get('/ChungChi/Tep/SMKCC1')).bytes.subarray(0, 5).toString(), '%PDF-');
  assert.equal((await anonymous.get(stored)).status, 404); assert.equal((await admin.get(stored)).status, 404); pass('PDF download authorized; static path blocked');
  assert.ok((await viewer.get('/ChungChi/Tep/SMKCC1')).location.includes('AccessDenied')); pass('cross-unit PDF access denied');
  rejected(await admin.post('/ChungChi/Create', { ...certificate, SoChungChi: 'SMKCC2' }, null, { name: 'duplicate.pdf', bytes: pdf }), 'đã có chứng chỉ', 'duplicate certification is rejected');
  rejected(await admin.post('/KetQua/Edit/SMKKQ1', result, '/KetQua/Create'), 'đã được cấp chứng chỉ', 'certified result cannot be modified');
  redirected(await admin.post('/ChungChi/ThuHoi', { id: 'SMKCC1' }, '/ChungChi/Details/SMKCC1'), 'revoke certificate with history retained');
  const before = Number(sql('SELECT COUNT(*) FROM CANHBAO;'));
  redirected(await admin.post('/Dashboard/QuetHan', {}, '/Dashboard'), 'manual expiry scan');
  const after = Number(sql('SELECT COUNT(*) FROM CANHBAO;')); assert.ok(after >= before);
  redirected(await admin.post('/Dashboard/QuetHan', {}, '/Dashboard'), 'repeat expiry scan');
  assert.equal(Number(sql('SELECT COUNT(*) FROM CANHBAO;')), after); pass('expiry scan does not duplicate alerts');
  assert.ok(Number(sql("SELECT COUNT(*) FROM NHATKYHEHTHONG WHERE HanhDong='EMAIL_BOQUA';")) > 0); pass('SMTP missing is skipped and audited');
  redirected(await ktv.post('/CanhBao/XuLy', { id: 'CBD003', trangThai: 'Đã xử lý', ghiChu: 'Đã kiểm tra', returnTo: 'details' }, '/CanhBao/Details/CBD003'), 'KTV closes alert');
  assert.equal(sql("SELECT TrangThaiXuLy FROM CANHBAO WHERE MaCB='CBD003';"), 'Đã xử lý');
  assert.ok(Number(sql("SELECT COUNT(*) FROM NHATKYHEHTHONG WHERE HanhDong='CAP_CHUNGCHI' AND MaDoiTuong='SMKCC1';")) > 0); pass('business audit persisted');
  const userId = sql("SELECT Id FROM TAIKHOAN WHERE Email='user@example.com';");
  redirected(await admin.post('/TaiKhoan/Khoa', { id: userId }, '/TaiKhoan'), 'admin locks account');
  response = await viewer.get('/Dashboard'); assert.equal(response.status, 302); assert.ok(response.location.includes('Login')); pass('lock invalidates active session');
  redirected(await admin.post('/TaiKhoan/MoKhoa', { id: userId }, '/TaiKhoan'), 'admin unlocks account');
  await viewer.login('user@example.com');
  redirected(await admin.post('/TaiKhoan/Create', { Email: 'smoke-operator@example.com', Password: 'Demo@123456', ConfirmPassword: 'Demo@123456', VaiTro: 'KyThuatVien', MaNV: 'NV003', MaDV: '' }), 'create account with assigned role');
  const operator = new Browser(); await operator.login('smoke-operator@example.com');
  const operatorId = sql("SELECT Id FROM TAIKHOAN WHERE Email='smoke-operator@example.com';");
  redirected(await admin.post('/TaiKhoan/DoiVaiTro', { id: operatorId, vaiTro: 'Admin' }, '/TaiKhoan'), 'change account role');
  assert.equal((await operator.get('/Dashboard')).status, 302); pass('role change invalidates old session');
  await operator.login('smoke-operator@example.com'); assert.equal((await operator.get('/TaiKhoan')).status, 200); pass('updated admin role is effective');
  redirected(await admin.post('/LichHieuChuan/Create', { ...schedule, MaLich: 'SMKL3', NgayDuKien: date(3) }), 'create disposable schedule');
  redirected(await admin.post('/LichHieuChuan/Huy', { id: 'SMKL3' }, '/LichHieuChuan'), 'cancel schedule');
  redirected(await admin.post('/LichHieuChuan/Delete', { id: 'SMKL3' }, '/LichHieuChuan'), 'delete unused schedule');
  redirected(await admin.post('/KetQua/Delete', { id: 'SMKKQ2' }, '/KetQua/Details/SMKKQ2'), 'delete uncertified result and standards');
  redirected(await admin.post('/LichHieuChuan/Delete', { id: 'SMKL2' }, '/LichHieuChuan'), 'delete schedule after result removal');
  redirected(await admin.post('/ChuKy/Delete', { maTB: 'SMKTB', loaiCongViec: 'Kiểm định' }, '/ChuKy'), 'delete unused composite cycle');
  redirected(await admin.post('/ThietBi/ThanhLy', { id: 'SMKTB' }, '/ThietBi/Details/SMKTB'), 'retire device');
  rejected(await admin.post('/LichHieuChuan/Create', { ...schedule, MaLich: 'SMKL4', NgayDuKien: date(4) }), 'thanh lý', 'reject retired equipment');
  for (const [route, id] of [['ChuanDo', 'SMKCD'], ['NhanVien', 'SMKNV']]) redirected(await admin.post('/' + route + '/Delete/' + id, { id }), 'delete unused ' + route);
  for (const [route, form, key] of [['DonVi', { ...unit, MaDV: 'SMKDELETE' }, 'MaDV'], ['NhaCungCap', { ...supplier, MaNCC: 'SMKDELETE' }, 'MaNCC']]) {
    redirected(await admin.post('/' + route + '/Create', form), 'create disposable ' + route);
    redirected(await admin.post('/' + route + '/Delete/' + form[key], { id: form[key] }), 'delete unused ' + route);
  }
  redirected(await admin.post('/ThietBi/Create', { ...equipment, MaTB: 'SMKTB2', SoSerial: 'SMOKE-DELETE', TrangThai: 'Đang sử dụng' }), 'create device for deletion');
  redirected(await admin.post('/ThietBi/Delete/SMKTB2', { id: 'SMKTB2' }), 'delete unused device');
  assert.equal(Number(sql("SELECT COUNT(*) FROM THIETBI WHERE MaTB='SMKTB2';")), 0);
  assert.equal(Number(sql("SELECT COUNT(*) FROM sys.foreign_keys WHERE delete_referential_action<>0;")), 0); pass('all foreign keys use NoAction');
  redirected(await viewer.post('/Account/Logout', {}, '/Dashboard'), 'logout');
  assert.equal((await viewer.get('/Dashboard')).status, 302);

  // Loopback SMTP sink: no mail leaves this machine. Verify MailKit send, dedup and failure retry state.
  let received = 0;
  smtpServer = net.createServer(socket => {
    smtpSockets.add(socket); socket.on('close', () => smtpSockets.delete(socket)); socket.on('error', () => {});
    socket.setEncoding('utf8'); socket.write('220 localhost IS119 test sink\r\n');
    let buffer = '', inData = false;
    socket.on('data', chunk => {
      buffer += chunk;
      for (;;) {
        const end = buffer.indexOf('\r\n'); if (end < 0) break;
        const line = buffer.slice(0, end); buffer = buffer.slice(end + 2);
        if (inData) { if (line === '.') { inData = false; received++; socket.write('250 queued locally\r\n'); } continue; }
        if (/^EHLO/i.test(line)) socket.write('250-localhost\r\n250 SIZE 6000000\r\n');
        else if (/^DATA$/i.test(line)) { inData = true; socket.write('354 End with dot\r\n'); }
        else if (/^QUIT/i.test(line)) socket.end('221 Bye\r\n');
        else socket.write('250 OK\r\n');
      }
    });
  });
  smtpServer.listen(0, '127.0.0.1'); await once(smtpServer, 'listening'); const smtpPort = smtpServer.address().port;
  await stop(); await start({ Smtp__Enabled: 'true', Smtp__Host: '127.0.0.1', Smtp__Port: String(smtpPort), Smtp__Security: 'None', Smtp__From: 'is119@example.com', Smtp__To: 'local-test@example.com' });
  await admin.login('admin@example.com');
  redirected(await admin.post('/Dashboard/QuetHan', {}, '/Dashboard'), 'scan sends email through loopback SMTP');
  assert.ok(received > 0); assert.ok(Number(sql('SELECT COUNT(*) FROM CANHBAO WHERE EmailDaGuiLuc IS NOT NULL;')) >= received); pass('MailKit delivery recorded in database');
  const delivered = received;
  redirected(await admin.post('/Dashboard/QuetHan', {}, '/Dashboard'), 'repeat SMTP scan');
  assert.equal(received, delivered); pass('sent emails are not resent');
  await new Promise(resolve => smtpServer.close(resolve));
  sql("UPDATE TOP(1) CANHBAO SET EmailDaGuiLuc=NULL,EmailLanThuCuoi=NULL,EmailLoi=NULL WHERE TrangThaiXuLy<>NCHAR(272)+NCHAR(227)+N' x'+NCHAR(7917)+N' l'+NCHAR(253);");
  redirected(await admin.post('/Dashboard/QuetHan', {}, '/Dashboard'), 'unreachable SMTP does not crash scan');
  assert.ok(Number(sql('SELECT COUNT(*) FROM CANHBAO WHERE EmailLoi IS NOT NULL AND EmailLanThuCuoi IS NOT NULL;')) > 0); pass('SMTP failure recorded for retry');
  assert.equal((await admin.get('/Dashboard')).status, 200); pass('app remains healthy after SMTP error');
  console.log(`\nSUCCESS: ${checks} HTTP/integration checks passed. Test database will be removed.`);
} catch (error) {
  console.error('FAIL: ' + error.stack); console.error('Server log tail:\n' + logs.slice(-6000)); process.exitCode = 1;
} finally {
  try {
    const stored = sql("SELECT TepDinhKem FROM CHUNGCHI WHERE SoChungChi LIKE 'SMK%';");
    for (const item of stored.split(/\r?\n/)) uploads.add(item.trim());
  } catch { }
  await stop();
  for (const socket of smtpSockets) socket.destroy();
  if (smtpServer?.listening) await new Promise(resolve => smtpServer.close(resolve));
  for (const relative of uploads) if (/^\/uploads\/chungchi\/[a-f0-9]{32}\.pdf$/.test(relative)) {
    fs.rmSync(path.join(root, 'wwwroot', relative.slice(1)), { force: true });
  }
  if (!/^IS119_Smoke_\d+_[a-f0-9-]+$/.test(database)) throw Error('Unsafe test database name.');
  try { sql(`IF DB_ID(N'${database}') IS NOT NULL BEGIN ALTER DATABASE [${database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${database}]; END`, 'master'); console.log('Removed isolated test database.'); }
  catch (error) { console.error('Test database cleanup failed: ' + error.message); process.exitCode = 1; }
}
