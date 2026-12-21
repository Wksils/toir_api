using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using toir_api.Features.Analytics;
using toir_api.Models;

namespace toir_api.Features.Export;

[ApiController]
[Route("api/[controller]")]
public class ExportController(AppDbContext db, IMemoryCache cache) : ControllerBase
{
    [HttpPost("workshop-report/link")]
    [Authorize]
    public async Task<IActionResult> CreateWorkshopReportLink(
        [FromQuery] int workshopId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken ct)
    {
        var workshop = await db.Workshops.FindAsync([workshopId], ct)
            ?? throw new KeyNotFoundException("Цех не найден.");

        var rows = await db.Database
            .SqlQueryRaw<WorkshopReportRow>(
                "SELECT block_name AS \"BlockName\", metric AS \"Metric\", val AS \"Val\" FROM workshop_report({0}, {1}, {2})",
                workshopId, from, to)
            .ToListAsync(ct);

        byte[] pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily("DejaVu Sans"));

                page.Header().Text($"Сводный отчёт ТОиР-Проф: {workshop.Name} ({from:dd.MM.yyyy} - {to:dd.MM.yyyy})")
                    .SemiBold().FontSize(14).FontColor(Colors.Blue.Darken2);

                page.Content().PaddingVertical(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(1);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Раздел").Bold();
                        header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Показатель").Bold();
                        header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Значение").Bold();
                    });

                    foreach (var r in rows)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(r.BlockName);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(r.Metric);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(r.Val.ToString("0.##"));
                    }
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Сформировано в ИС «ТОиР-Проф» | Страница ");
                    x.CurrentPageNumber();
                });
            });
        }).GeneratePdf();

        var token = Guid.NewGuid().ToString("N");
        cache.Set($"pdf_{token}", pdfBytes, TimeSpan.FromSeconds(15));

        var url = Url.Action(nameof(DownloadByToken), new { token });
        return Ok(new { downloadUrl = url, expiresInSeconds = 15 });
    }

    [HttpGet("download/{token}")]
    [AllowAnonymous]
    public IActionResult DownloadByToken(string token)
    {
        if (!cache.TryGetValue($"pdf_{token}", out byte[]? pdfBytes) || pdfBytes is null)
        {
            return NotFound(new
            {
                success = false,
                data = (object?)null,
                message = "Срок действия ссылки (15 сек) истёк или ссылка неверна.",
                error_code = "LINK_EXPIRED"
            });
        }

        return File(pdfBytes, "application/pdf", $"toir_report_{token}.pdf");
    }
}