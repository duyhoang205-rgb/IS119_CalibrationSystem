using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IS119_CalibrationSystem.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DONVI",
                columns: table => new
                {
                    MaDV = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenDV = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NguoiPhuTrach = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SDT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DiaChi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DONVI", x => x.MaDV);
                });

            migrationBuilder.CreateTable(
                name: "NHACUNGCAP",
                columns: table => new
                {
                    MaNCC = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenNCC = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SDT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DiaChi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NHACUNGCAP", x => x.MaNCC);
                });

            migrationBuilder.CreateTable(
                name: "NHANVIEN",
                columns: table => new
                {
                    MaNV = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ChucVu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NHANVIEN", x => x.MaNV);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CHUANDO",
                columns: table => new
                {
                    MaChuan = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenChuan = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PhamViDo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NgayHetHanHL = table.Column<DateTime>(type: "date", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaNCC = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CHUANDO", x => x.MaChuan);
                    table.ForeignKey(
                        name: "FK_CHUANDO_NHACUNGCAP_MaNCC",
                        column: x => x.MaNCC,
                        principalTable: "NHACUNGCAP",
                        principalColumn: "MaNCC");
                });

            migrationBuilder.CreateTable(
                name: "THIETBI",
                columns: table => new
                {
                    MaTB = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenTB = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SoSerial = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaQR = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaDV = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaNCC = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_THIETBI", x => x.MaTB);
                    table.ForeignKey(
                        name: "FK_THIETBI_DONVI_MaDV",
                        column: x => x.MaDV,
                        principalTable: "DONVI",
                        principalColumn: "MaDV");
                    table.ForeignKey(
                        name: "FK_THIETBI_NHACUNGCAP_MaNCC",
                        column: x => x.MaNCC,
                        principalTable: "NHACUNGCAP",
                        principalColumn: "MaNCC");
                });

            migrationBuilder.CreateTable(
                name: "TAIKHOAN",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MaNV = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MaDV = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TAIKHOAN", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TAIKHOAN_DONVI_MaDV",
                        column: x => x.MaDV,
                        principalTable: "DONVI",
                        principalColumn: "MaDV");
                    table.ForeignKey(
                        name: "FK_TAIKHOAN_NHANVIEN_MaNV",
                        column: x => x.MaNV,
                        principalTable: "NHANVIEN",
                        principalColumn: "MaNV");
                });

            migrationBuilder.CreateTable(
                name: "CHUKYHIEUCHUAN",
                columns: table => new
                {
                    MaTB = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LoaiCongViec = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ChuKy = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CHUKYHIEUCHUAN", x => new { x.MaTB, x.LoaiCongViec });
                    table.ForeignKey(
                        name: "FK_CHUKYHIEUCHUAN_THIETBI_MaTB",
                        column: x => x.MaTB,
                        principalTable: "THIETBI",
                        principalColumn: "MaTB");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_TAIKHOAN_UserId",
                        column: x => x.UserId,
                        principalTable: "TAIKHOAN",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_TAIKHOAN_UserId",
                        column: x => x.UserId,
                        principalTable: "TAIKHOAN",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_TAIKHOAN_UserId",
                        column: x => x.UserId,
                        principalTable: "TAIKHOAN",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_TAIKHOAN_UserId",
                        column: x => x.UserId,
                        principalTable: "TAIKHOAN",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NHATKYHEHTHONG",
                columns: table => new
                {
                    MaNK = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    HanhDong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TenBang = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    MaDoiTuong = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    NoiDung = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    DiaChiIP = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NHATKYHEHTHONG", x => x.MaNK);
                    table.ForeignKey(
                        name: "FK_NHATKYHEHTHONG_TAIKHOAN_UserId",
                        column: x => x.UserId,
                        principalTable: "TAIKHOAN",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LICHHIEUCHUAN",
                columns: table => new
                {
                    MaLich = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LoaiCongViec = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NgayDuKien = table.Column<DateTime>(type: "date", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaTB = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaNV = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MaNCC_ThueNgoai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LICHHIEUCHUAN", x => x.MaLich);
                    table.CheckConstraint("CK_LICHHIEUCHUAN_NguoiThucHien", "[MaNV] IS NOT NULL OR [MaNCC_ThueNgoai] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_LICHHIEUCHUAN_CHUKYHIEUCHUAN_MaTB_LoaiCongViec",
                        columns: x => new { x.MaTB, x.LoaiCongViec },
                        principalTable: "CHUKYHIEUCHUAN",
                        principalColumns: new[] { "MaTB", "LoaiCongViec" });
                    table.ForeignKey(
                        name: "FK_LICHHIEUCHUAN_NHACUNGCAP_MaNCC_ThueNgoai",
                        column: x => x.MaNCC_ThueNgoai,
                        principalTable: "NHACUNGCAP",
                        principalColumn: "MaNCC");
                    table.ForeignKey(
                        name: "FK_LICHHIEUCHUAN_NHANVIEN_MaNV",
                        column: x => x.MaNV,
                        principalTable: "NHANVIEN",
                        principalColumn: "MaNV");
                    table.ForeignKey(
                        name: "FK_LICHHIEUCHUAN_THIETBI_MaTB",
                        column: x => x.MaTB,
                        principalTable: "THIETBI",
                        principalColumn: "MaTB");
                });

            migrationBuilder.CreateTable(
                name: "KETQUA",
                columns: table => new
                {
                    MaKQ = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NgayThucHien = table.Column<DateTime>(type: "date", nullable: false),
                    GiaTriDo = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    SaiSo = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    KetLuan = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaLich = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KETQUA", x => x.MaKQ);
                    table.ForeignKey(
                        name: "FK_KETQUA_LICHHIEUCHUAN_MaLich",
                        column: x => x.MaLich,
                        principalTable: "LICHHIEUCHUAN",
                        principalColumn: "MaLich");
                });

            migrationBuilder.CreateTable(
                name: "CHUNGCHI",
                columns: table => new
                {
                    SoChungChi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NgayCap = table.Column<DateTime>(type: "date", nullable: false),
                    NgayHetHan = table.Column<DateTime>(type: "date", nullable: false),
                    TepDinhKem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaKQ = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CHUNGCHI", x => x.SoChungChi);
                    table.ForeignKey(
                        name: "FK_CHUNGCHI_KETQUA_MaKQ",
                        column: x => x.MaKQ,
                        principalTable: "KETQUA",
                        principalColumn: "MaKQ");
                });

            migrationBuilder.CreateTable(
                name: "SUDUNGCHUAN",
                columns: table => new
                {
                    MaKQ = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaChuan = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SUDUNGCHUAN", x => new { x.MaKQ, x.MaChuan });
                    table.ForeignKey(
                        name: "FK_SUDUNGCHUAN_CHUANDO_MaChuan",
                        column: x => x.MaChuan,
                        principalTable: "CHUANDO",
                        principalColumn: "MaChuan");
                    table.ForeignKey(
                        name: "FK_SUDUNGCHUAN_KETQUA_MaKQ",
                        column: x => x.MaKQ,
                        principalTable: "KETQUA",
                        principalColumn: "MaKQ");
                });

            migrationBuilder.CreateTable(
                name: "CANHBAO",
                columns: table => new
                {
                    MaCB = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LoaiCanhBao = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NgayDenHan = table.Column<DateTime>(type: "date", nullable: false),
                    MucDo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TrangThaiXuLy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaTB = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MaChuan = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SoChungChi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaNV = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CANHBAO", x => x.MaCB);
                    table.CheckConstraint("CK_CANHBAO_MotDoiTuong", "(CASE WHEN [MaTB] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [MaChuan] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [SoChungChi] IS NOT NULL THEN 1 ELSE 0 END) = 1");
                    table.ForeignKey(
                        name: "FK_CANHBAO_CHUANDO_MaChuan",
                        column: x => x.MaChuan,
                        principalTable: "CHUANDO",
                        principalColumn: "MaChuan");
                    table.ForeignKey(
                        name: "FK_CANHBAO_CHUNGCHI_SoChungChi",
                        column: x => x.SoChungChi,
                        principalTable: "CHUNGCHI",
                        principalColumn: "SoChungChi");
                    table.ForeignKey(
                        name: "FK_CANHBAO_NHANVIEN_MaNV",
                        column: x => x.MaNV,
                        principalTable: "NHANVIEN",
                        principalColumn: "MaNV");
                    table.ForeignKey(
                        name: "FK_CANHBAO_THIETBI_MaTB",
                        column: x => x.MaTB,
                        principalTable: "THIETBI",
                        principalColumn: "MaTB");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_CANHBAO_MaChuan",
                table: "CANHBAO",
                column: "MaChuan");

            migrationBuilder.CreateIndex(
                name: "IX_CANHBAO_MaNV",
                table: "CANHBAO",
                column: "MaNV");

            migrationBuilder.CreateIndex(
                name: "IX_CANHBAO_MaTB",
                table: "CANHBAO",
                column: "MaTB");

            migrationBuilder.CreateIndex(
                name: "IX_CANHBAO_SoChungChi",
                table: "CANHBAO",
                column: "SoChungChi");

            migrationBuilder.CreateIndex(
                name: "IX_CHUANDO_MaNCC",
                table: "CHUANDO",
                column: "MaNCC");

            migrationBuilder.CreateIndex(
                name: "IX_CHUNGCHI_MaKQ",
                table: "CHUNGCHI",
                column: "MaKQ",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KETQUA_MaLich",
                table: "KETQUA",
                column: "MaLich",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LICHHIEUCHUAN_MaNCC_ThueNgoai",
                table: "LICHHIEUCHUAN",
                column: "MaNCC_ThueNgoai");

            migrationBuilder.CreateIndex(
                name: "IX_LICHHIEUCHUAN_MaNV",
                table: "LICHHIEUCHUAN",
                column: "MaNV");

            migrationBuilder.CreateIndex(
                name: "IX_LICHHIEUCHUAN_MaTB_LoaiCongViec",
                table: "LICHHIEUCHUAN",
                columns: new[] { "MaTB", "LoaiCongViec" });

            migrationBuilder.CreateIndex(
                name: "IX_NHATKYHEHTHONG_ThoiGian",
                table: "NHATKYHEHTHONG",
                column: "ThoiGian");

            migrationBuilder.CreateIndex(
                name: "IX_NHATKYHEHTHONG_UserId",
                table: "NHATKYHEHTHONG",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SUDUNGCHUAN_MaChuan",
                table: "SUDUNGCHUAN",
                column: "MaChuan");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "TAIKHOAN",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_TAIKHOAN_MaDV",
                table: "TAIKHOAN",
                column: "MaDV");

            migrationBuilder.CreateIndex(
                name: "IX_TAIKHOAN_MaNV",
                table: "TAIKHOAN",
                column: "MaNV");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "TAIKHOAN",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_THIETBI_MaDV",
                table: "THIETBI",
                column: "MaDV");

            migrationBuilder.CreateIndex(
                name: "IX_THIETBI_MaNCC",
                table: "THIETBI",
                column: "MaNCC");

            migrationBuilder.CreateIndex(
                name: "IX_THIETBI_MaQR",
                table: "THIETBI",
                column: "MaQR",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "CANHBAO");

            migrationBuilder.DropTable(
                name: "NHATKYHEHTHONG");

            migrationBuilder.DropTable(
                name: "SUDUNGCHUAN");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "CHUNGCHI");

            migrationBuilder.DropTable(
                name: "TAIKHOAN");

            migrationBuilder.DropTable(
                name: "CHUANDO");

            migrationBuilder.DropTable(
                name: "KETQUA");

            migrationBuilder.DropTable(
                name: "LICHHIEUCHUAN");

            migrationBuilder.DropTable(
                name: "CHUKYHIEUCHUAN");

            migrationBuilder.DropTable(
                name: "NHANVIEN");

            migrationBuilder.DropTable(
                name: "THIETBI");

            migrationBuilder.DropTable(
                name: "DONVI");

            migrationBuilder.DropTable(
                name: "NHACUNGCAP");
        }
    }
}
