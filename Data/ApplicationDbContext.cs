using IS119_CalibrationSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<DONVI> DONVI => Set<DONVI>();
    public DbSet<NHACUNGCAP> NHACUNGCAP => Set<NHACUNGCAP>();
    public DbSet<NHANVIEN> NHANVIEN => Set<NHANVIEN>();
    public DbSet<THIETBI> THIETBI => Set<THIETBI>();
    public DbSet<CHUANDO> CHUANDO => Set<CHUANDO>();
    public DbSet<CHUKYHIEUCHUAN> CHUKYHIEUCHUAN => Set<CHUKYHIEUCHUAN>();
    public DbSet<LICHHIEUCHUAN> LICHHIEUCHUAN => Set<LICHHIEUCHUAN>();
    public DbSet<KETQUA> KETQUA => Set<KETQUA>();
    public DbSet<SUDUNGCHUAN> SUDUNGCHUAN => Set<SUDUNGCHUAN>();
    public DbSet<CHUNGCHI> CHUNGCHI => Set<CHUNGCHI>();
    public DbSet<CANHBAO> CANHBAO => Set<CANHBAO>();
    public DbSet<NHATKYHEHTHONG> NHATKYHEHTHONG => Set<NHATKYHEHTHONG>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<DONVI>(entity =>
        {
            entity.ToTable("DONVI");
            entity.HasKey(x => x.MaDV);
        });
        builder.Entity<NHACUNGCAP>(entity =>
        {
            entity.ToTable("NHACUNGCAP");
            entity.HasKey(x => x.MaNCC);
        });
        builder.Entity<NHANVIEN>(entity =>
        {
            entity.ToTable("NHANVIEN");
            entity.HasKey(x => x.MaNV);
        });
        builder.Entity<THIETBI>(entity =>
        {
            entity.ToTable("THIETBI");
            entity.HasKey(x => x.MaTB);
            entity.HasIndex(x => x.MaQR).IsUnique();
            entity.HasOne(x => x.DonVi).WithMany(x => x.ThietBis).HasForeignKey(x => x.MaDV);
            entity.HasOne(x => x.NhaCungCap).WithMany(x => x.ThietBis).HasForeignKey(x => x.MaNCC);
        });
        builder.Entity<CHUANDO>(entity =>
        {
            entity.ToTable("CHUANDO");
            entity.HasKey(x => x.MaChuan);
            entity.Property(x => x.NgayHetHanHL).HasColumnType("date");
            entity.HasOne(x => x.NhaCungCap).WithMany(x => x.ChuanDos).HasForeignKey(x => x.MaNCC);
        });
        builder.Entity<CHUKYHIEUCHUAN>(entity =>
        {
            entity.ToTable("CHUKYHIEUCHUAN");
            entity.ToTable(table => table.HasCheckConstraint("CK_CHUKYHIEUCHUAN_ChuKy", "[ChuKy] BETWEEN 1 AND 120"));
            entity.HasKey(x => new { x.MaTB, x.LoaiCongViec });
            entity.HasOne(x => x.ThietBi).WithMany(x => x.ChuKyHieuChuans).HasForeignKey(x => x.MaTB);
        });
        builder.Entity<LICHHIEUCHUAN>(entity =>
        {
            entity.ToTable("LICHHIEUCHUAN", table => table.HasCheckConstraint(
                "CK_LICHHIEUCHUAN_NguoiThucHien", "([MaNV] IS NOT NULL AND [MaNCC_ThueNgoai] IS NULL) OR ([MaNV] IS NULL AND [MaNCC_ThueNgoai] IS NOT NULL)"));
            entity.HasKey(x => x.MaLich);
            entity.HasIndex(x => new { x.MaTB, x.LoaiCongViec, x.NgayDuKien }).IsUnique();
            entity.Property(x => x.NgayDuKien).HasColumnType("date");
            entity.HasOne(x => x.ThietBi).WithMany(x => x.LichHieuChuans).HasForeignKey(x => x.MaTB);
            entity.HasOne(x => x.ChuKyHieuChuan).WithMany(x => x.LichHieuChuans)
                .HasForeignKey(x => new { x.MaTB, x.LoaiCongViec });
            entity.HasOne(x => x.NhanVien).WithMany(x => x.LichHieuChuans).HasForeignKey(x => x.MaNV);
            entity.HasOne(x => x.NhaCungCapThueNgoai).WithMany(x => x.LichHieuChuans)
                .HasForeignKey(x => x.MaNCC_ThueNgoai);
        });
        builder.Entity<KETQUA>(entity =>
        {
            entity.ToTable("KETQUA");
            entity.HasKey(x => x.MaKQ);
            entity.HasIndex(x => x.MaLich).IsUnique();
            entity.Property(x => x.NgayThucHien).HasColumnType("date");
            entity.Property(x => x.GiaTriDo).HasPrecision(18, 6);
            entity.Property(x => x.SaiSo).HasPrecision(18, 6);
            entity.Property(x => x.GioiHanSaiSo).HasPrecision(18, 6).HasDefaultValue(0.5m);
            entity.HasOne(x => x.LichHieuChuan).WithOne(x => x.KetQua).HasForeignKey<KETQUA>(x => x.MaLich);
        });
        builder.Entity<SUDUNGCHUAN>(entity =>
        {
            entity.ToTable("SUDUNGCHUAN");
            entity.HasKey(x => new { x.MaKQ, x.MaChuan });
            entity.HasOne(x => x.KetQua).WithMany(x => x.SuDungChuans).HasForeignKey(x => x.MaKQ);
            entity.HasOne(x => x.ChuanDo).WithMany(x => x.SuDungChuans).HasForeignKey(x => x.MaChuan);
        });
        builder.Entity<CHUNGCHI>(entity =>
        {
            entity.ToTable("CHUNGCHI");
            entity.HasKey(x => x.SoChungChi);
            entity.HasIndex(x => x.MaKQ).IsUnique();
            entity.Property(x => x.NgayCap).HasColumnType("date");
            entity.Property(x => x.NgayHetHan).HasColumnType("date");
            entity.HasOne(x => x.KetQua).WithOne(x => x.ChungChi).HasForeignKey<CHUNGCHI>(x => x.MaKQ);
        });
        builder.Entity<CANHBAO>(entity =>
        {
            entity.ToTable("CANHBAO", table => table.HasCheckConstraint("CK_CANHBAO_MotDoiTuong",
                "(CASE WHEN [MaTB] IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN [MaChuan] IS NOT NULL THEN 1 ELSE 0 END + " +
                "CASE WHEN [SoChungChi] IS NOT NULL THEN 1 ELSE 0 END) = 1"));
            entity.HasKey(x => x.MaCB);
            entity.Property(x => x.NgayDenHan).HasColumnType("date");
            entity.HasOne(x => x.ThietBi).WithMany(x => x.CanhBaos).HasForeignKey(x => x.MaTB);
            entity.HasOne(x => x.ChuanDo).WithMany(x => x.CanhBaos).HasForeignKey(x => x.MaChuan);
            entity.HasOne(x => x.ChungChi).WithMany(x => x.CanhBaos).HasForeignKey(x => x.SoChungChi);
            entity.HasOne(x => x.NhanVien).WithMany(x => x.CanhBaos).HasForeignKey(x => x.MaNV);
        });
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("TAIKHOAN");
            entity.HasOne(x => x.NhanVien).WithMany(x => x.TaiKhoans).HasForeignKey(x => x.MaNV);
            entity.HasOne(x => x.DonVi).WithMany(x => x.TaiKhoans).HasForeignKey(x => x.MaDV);
        });
        builder.Entity<NHATKYHEHTHONG>(entity =>
        {
            entity.ToTable("NHATKYHEHTHONG");
            entity.HasKey(x => x.MaNK);
            entity.Property(x => x.ThoiGian).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => x.ThoiGian);
            entity.HasOne(x => x.TaiKhoan).WithMany(x => x.NhatKys).HasForeignKey(x => x.UserId);
        });

        // Áp dụng cả các quan hệ Identity để không có đường xóa dây chuyền.
        foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(x => x.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
        }
    }
}
