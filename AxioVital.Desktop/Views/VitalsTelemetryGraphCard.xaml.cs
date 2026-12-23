using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using System;

namespace AxioVital.Desktop.Views;

public sealed partial class VitalsTelemetryGraphCard : UserControl
{
    public VitalsTelemetryGraphCard()
    {
        this.InitializeComponent();
    }

    public void Configure(
        string title, 
        string tooltip, 
        string yTop, 
        string yMidTop, 
        string yMid, 
        string yMidBot, 
        string yBot, 
        SolidColorBrush strokeBrush, 
        Brush fillBrush, 
        string curvePathData, 
        string areaPathData, 
        bool hasTooltipMarker = false, 
        string tooltipTime = "08:50", 
        string tooltipValue = "total : 600")
    {
        CardTitleText.Text = title;
        ToolTipService.SetToolTip(CardInfoIcon, tooltip);

        YTopText.Text = yTop;
        YMidTopText.Text = yMidTop;
        YMidText.Text = yMid;
        YMidBotText.Text = yMidBot;
        YBotText.Text = yBot;

        CurveStrokePath.Stroke = strokeBrush;
        AreaFillPath.Fill = fillBrush;

        try
        {
            if (!string.IsNullOrEmpty(curvePathData))
            {
                var curveObj = (Microsoft.UI.Xaml.Shapes.Path)XamlReader.Load(
                    $"<Path xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Data=\"{curvePathData}\" />");
                CurveStrokePath.Data = curveObj.Data;
            }

            if (!string.IsNullOrEmpty(areaPathData))
            {
                var areaObj = (Microsoft.UI.Xaml.Shapes.Path)XamlReader.Load(
                    $"<Path xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Data=\"{areaPathData}\" />");
                AreaFillPath.Data = areaObj.Data;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VitalsTelemetryGraphCard] Geometry load error: {ex.Message}");
        }

        if (hasTooltipMarker)
        {
            MarkerTooltipCanvas.Visibility = Visibility.Visible;
            TooltipTimeText.Text = tooltipTime;
            TooltipValueText.Text = tooltipValue;
        }
        else
        {
            MarkerTooltipCanvas.Visibility = Visibility.Collapsed;
        }
    }

    private void OnIntervalSelected(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item)
        {
            IntervalText.Text = item.Text;
        }
    }

    private void OnStatisticSelected(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item)
        {
            StatisticText.Text = item.Text;
        }
    }
}

