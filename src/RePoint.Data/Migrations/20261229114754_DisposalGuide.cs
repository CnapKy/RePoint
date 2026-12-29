using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RePoint.Data.Migrations
{
    /// <inheritdoc />
    public partial class DisposalGuide : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DisposalRule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Tags = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Tip = table.Column<string>(type: "nvarchar(700)", maxLength: 700, nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DisposalRule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DisposalRule_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "Materials",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                table: "DisposalRule",
                columns: new[] { "Id", "MaterialId", "Name", "Tags", "Tip" },
                values: new object[,]
                {
                    { 1, 2, "Пластмасова бутилка", "PET вода пластмаса шише бутилки", "Изпразни и смачкай бутилката. Провери маркировката на контейнера за опаковки." },
                    { 2, 5, "Батерия", "батерии акумулаторни", "Потърси специализиран съд за негодни батерии. Не ги смесвай с опаковки." },
                    { 3, null, "Автомобилна гума", "стара автомобилна гума гуми автомобилни", "Провери къде общината приема излезли от употреба гуми." },
                    { 4, null, "Мобилен телефон", "телефони смартфон GSM електроника", "Изтрий личните си данни и го предай заедно с другата малка електроника в специализиран пункт." },
                    { 5, 1, "Кутия от пица", "картон кутии за пица хартия", "Отдели чистия и сух картон. Мазните части и остатъците от храна не са за контейнера за хартия." },
                    { 6, 3, "Стъклен буркан", "буркани стъкло компот", "Изпразни буркана и свали капачката. Не добавяй керамика или огледала." },
                    { 7, null, "Електроуред", "хладилник пералня уред електроуреди техника", "Провери графика за събиране на електрическо оборудване. Уточни предварително начина на транспортиране." },
                    { 8, null, "Стари дрехи", "стар текстил тениска панталон", "Отдели годните за повторна употреба дрехи. Провери условията на специализираните контейнери за текстил." }
                });

            migrationBuilder.CreateIndex(
                name: "IX_DisposalRule_MaterialId",
                table: "DisposalRule",
                column: "MaterialId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DisposalRule");
        }
    }
}
