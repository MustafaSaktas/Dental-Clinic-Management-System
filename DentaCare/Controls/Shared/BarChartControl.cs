using System.ComponentModel;
using DentaCare.Helpers;
using DentaCare.Models;

namespace DentaCare.Controls.Shared;

/// <summary>
/// Lightweight GDI+ bar chart control with zero external NuGet dependencies.
/// </summary>
public class BarChartControl : ScrollableControl
{
    private const int PaddingLeft = 42;
    private const int PaddingRight = 24;
    private IReadOnlyList<ChartDataPoint> _data = [];

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ChartTitle { get; set; } = string.Empty;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BarColor { get; set; } = ThemeManager.Primary;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<string, string> LabelFormatter { get; init; } = label => label;

    public BarChartControl()
    {
        DoubleBuffered = true;
        AutoScroll = true;
        BackColor = ThemeManager.Surface;
        ResizeRedraw = true;
    }

    public void SetData(IReadOnlyList<ChartDataPoint> data)
    {
        _data = data;
        RefreshLabels();
    }

    internal void RefreshLabels()
    {
        var data = _data;
        // Keep the full labels readable when the chart is narrow.
        int labelWidth = data.Count == 0 ? 0 : data.Max(point =>
            TextRenderer.MeasureText(LabelFormatter(point.Label), ThemeManager.FontSmall).Width);
        AutoScrollMinSize = data.Count == 0 ? Size.Empty
            : new Size(PaddingLeft + PaddingRight + (labelWidth + 8) * data.Count, 0);
        AutoScrollPosition = Point.Empty;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        // Border
        using (var borderPen = new Pen(ThemeManager.Border, 1))
            g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

        int paddingLeft = PaddingLeft + AutoScrollPosition.X;
        int paddingTop = string.IsNullOrEmpty(ChartTitle) ? 20 : 48;
        int paddingBottom = Math.Max(42, ThemeManager.FontSmall.Height + 20);

        if (!string.IsNullOrEmpty(ChartTitle))
        {
            using var titleBrush = new SolidBrush(ThemeManager.TextPrimary);
            g.DrawString(Language.Text(ChartTitle), ThemeManager.FontSubheading, titleBrush, 18, 16);
        }

        int chartWidth = Math.Max(ClientSize.Width, AutoScrollMinSize.Width) - PaddingLeft - PaddingRight;
        int chartHeight = Math.Max(10, ClientSize.Height - paddingTop - paddingBottom);

        if (_data.Count == 0)
        {
            using var emptyBrush = new SolidBrush(ThemeManager.TextMuted);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(Language.Text("No data available"), ThemeManager.FontBody, emptyBrush, ClientRectangle, sf);
            return;
        }

        int maxVal = Math.Max(1, _data.Max(d => d.Value));
        int step = (int)Math.Ceiling(maxVal / 4.0);
        int gridLines = (int)Math.Ceiling(maxVal / (double)step);
        long axisMax = (long)gridLines * step;

        using var gridPen = new Pen(ColorTranslator.FromHtml("#E2E8F0"), 1);
        using var axisBrush = new SolidBrush(ThemeManager.TextMuted);

        for (int i = 0; i <= gridLines; i++)
        {
            float ratio = i / (float)gridLines;
            float y = paddingTop + chartHeight - (ratio * chartHeight);
            g.DrawLine(gridPen, paddingLeft, y, paddingLeft + chartWidth, y);

            long labelVal = (long)i * step;
            var size = g.MeasureString(labelVal.ToString(), ThemeManager.FontSmall);
            g.DrawString(labelVal.ToString(), ThemeManager.FontSmall, axisBrush, paddingLeft - size.Width - 6, y - size.Height / 2);
        }

        float slotWidth = chartWidth / (float)_data.Count;
        float barWidth = Math.Min(54f, slotWidth * 0.55f);

        using var barBrush = new SolidBrush(BarColor);
        using var valueBrush = new SolidBrush(ThemeManager.TextPrimary);
        using var labelBrush = new SolidBrush(ThemeManager.TextMuted);
        using var centerFormat = new StringFormat { Alignment = StringAlignment.Center };

        for (int i = 0; i < _data.Count; i++)
        {
            var point = _data[i];
            float centerX = paddingLeft + slotWidth * i + slotWidth / 2f;
            float barHeight = (point.Value / (float)axisMax) * chartHeight;
            float x = centerX - barWidth / 2f;
            float y = paddingTop + chartHeight - barHeight;

            if (barHeight > 0)
            {
                g.FillRectangle(barBrush, x, y, barWidth, barHeight);
            }

            g.DrawString(point.Value.ToString(), ThemeManager.FontSmall, valueBrush,
                new RectangleF(x - 10, Math.Max(paddingTop - 16, y - 18), barWidth + 20, 16), centerFormat);

            g.DrawString(LabelFormatter(point.Label), ThemeManager.FontSmall, labelBrush,
                new RectangleF(centerX - slotWidth / 2f, paddingTop + chartHeight + 8, slotWidth, paddingBottom - 8), centerFormat);
        }
    }
}
