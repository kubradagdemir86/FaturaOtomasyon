using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FaturaOtomasyon.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class IlkVeritabani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Firmalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Unvan = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    VergiNo = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    VergiDairesi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Adres = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Eposta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Firmalar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kategoriler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kategoriler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Faturalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FirmaId = table.Column<int>(type: "int", nullable: false),
                    KategoriId = table.Column<int>(type: "int", nullable: true),
                    FaturaNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Ettn = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FaturaTarihi = table.Column<DateTime>(type: "date", nullable: false),
                    SonOdemeTarihi = table.Column<DateTime>(type: "date", nullable: true),
                    AraToplam = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    KdvTutari = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GenelToplam = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ParaBirimi = table.Column<string>(type: "nchar(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Notlar = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Faturalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Faturalar_Firmalar_FirmaId",
                        column: x => x.FirmaId,
                        principalTable: "Firmalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Faturalar_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Belgeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FaturaId = table.Column<int>(type: "int", nullable: true),
                    OrijinalDosyaAdi = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    KayitYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BelgeTuru = table.Column<int>(type: "int", nullable: false),
                    DosyaBoyutu = table.Column<long>(type: "bigint", nullable: false),
                    DosyaHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    HamMetin = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OcrKullanildiMi = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Belgeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Belgeler_Faturalar_FaturaId",
                        column: x => x.FaturaId,
                        principalTable: "Faturalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DogrulamaUyarilari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FaturaId = table.Column<int>(type: "int", nullable: false),
                    Tur = table.Column<int>(type: "int", nullable: false),
                    Seviye = table.Column<int>(type: "int", nullable: false),
                    Mesaj = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CozulduMu = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DogrulamaUyarilari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DogrulamaUyarilari_Faturalar_FaturaId",
                        column: x => x.FaturaId,
                        principalTable: "Faturalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FaturaKalemleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FaturaId = table.Column<int>(type: "int", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Miktar = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    KdvOrani = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaturaKalemleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FaturaKalemleri_Faturalar_FaturaId",
                        column: x => x.FaturaId,
                        principalTable: "Faturalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "YapayZekaAnalizleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BelgeId = table.Column<int>(type: "int", nullable: false),
                    Saglayici = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModelAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    HamYanitJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GenelGuvenSkoru = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    SureMs = table.Column<int>(type: "int", nullable: false),
                    BasariliMi = table.Column<bool>(type: "bit", nullable: false),
                    HataMesaji = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YapayZekaAnalizleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YapayZekaAnalizleri_Belgeler_BelgeId",
                        column: x => x.BelgeId,
                        principalTable: "Belgeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Kategoriler",
                columns: new[] { "Id", "Aciklama", "Ad", "GuncellemeTarihi", "OlusturmaTarihi" },
                values: new object[,]
                {
                    { 1, "Elektrik faturaları", "Elektrik", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, "Su faturaları", "Su", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 3, "Doğalgaz ve ısınma faturaları", "Doğalgaz", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 4, "İnternet, telefon, GSM faturaları", "İletişim", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 5, "İşyeri kira bedelleri", "Kira", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 6, "Kırtasiye, ofis malzemesi, sarf", "Kırtasiye ve Ofis", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 7, "Yazılım, abonelik, bulut hizmetleri", "Yazılım ve Lisans", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 8, "Bilgisayar, elektronik ve demirbaş alımları", "Donanım", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 9, "Akaryakıt, kargo, taşımacılık", "Ulaşım ve Yakıt", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 10, "Market, restoran, yemek hizmetleri", "Yiyecek ve İçecek", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 11, "Danışmanlık, bakım, temizlik vb. hizmetler", "Hizmet", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 12, "Diğer giderler", "Diğer", null, new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Belgeler_DosyaHash",
                table: "Belgeler",
                column: "DosyaHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Belgeler_FaturaId",
                table: "Belgeler",
                column: "FaturaId",
                unique: true,
                filter: "[FaturaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DogrulamaUyarilari_FaturaId",
                table: "DogrulamaUyarilari",
                column: "FaturaId");

            migrationBuilder.CreateIndex(
                name: "IX_FaturaKalemleri_FaturaId",
                table: "FaturaKalemleri",
                column: "FaturaId");

            migrationBuilder.CreateIndex(
                name: "IX_Faturalar_Ettn",
                table: "Faturalar",
                column: "Ettn",
                unique: true,
                filter: "[Ettn] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Faturalar_FaturaTarihi",
                table: "Faturalar",
                column: "FaturaTarihi");

            migrationBuilder.CreateIndex(
                name: "IX_Faturalar_FirmaId_FaturaNo",
                table: "Faturalar",
                columns: new[] { "FirmaId", "FaturaNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Faturalar_KategoriId",
                table: "Faturalar",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_Firmalar_VergiNo",
                table: "Firmalar",
                column: "VergiNo",
                unique: true,
                filter: "[VergiNo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Kategoriler_Ad",
                table: "Kategoriler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YapayZekaAnalizleri_BelgeId",
                table: "YapayZekaAnalizleri",
                column: "BelgeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DogrulamaUyarilari");

            migrationBuilder.DropTable(
                name: "FaturaKalemleri");

            migrationBuilder.DropTable(
                name: "YapayZekaAnalizleri");

            migrationBuilder.DropTable(
                name: "Belgeler");

            migrationBuilder.DropTable(
                name: "Faturalar");

            migrationBuilder.DropTable(
                name: "Firmalar");

            migrationBuilder.DropTable(
                name: "Kategoriler");
        }
    }
}
