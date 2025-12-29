using System.Text;
using Microsoft.Maui.Storage;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Maui.Skia;
using OxyPlot.Series;
using OxyPlot.Legends;
using PalmSens.Core.Simplified;
using PalmSens.Core.Simplified.Data;
using PalmSens.Data;
namespace PSSessionViewer;
public partial class MainPage : ContentPage
{
    private List<CurveInfo> _curveInfoList = new();
    private bool _showGrid = true;
    private bool _smartScaling = true;
    private bool _showSymbols = false;
    private List<OxyPlot.Annotations.Annotation> _peakAnnotations = new();

    public MainPage()
    {
        InitializeComponent();
        InitializeEmptyPlot();
    }

    private void InitializeEmptyPlot()
    {
        var model = new PlotModel
        {
            Title = "PS Session Viewer",
            Background = OxyColors.White,
            PlotAreaBorderColor = OxyColors.Black,
            PlotAreaBorderThickness = new OxyThickness(1)
        };

        // Add default X-axis
        model.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Bottom,
            Title = "X-Axis",
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = OxyColor.FromRgb(220, 220, 220),
            MinorGridlineStyle = LineStyle.Dot,
            MinorGridlineColor = OxyColor.FromRgb(240, 240, 240),
            TicklineColor = OxyColors.Black
        });

        // Add default Y-axis
        model.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Left,
            Title = "Y-Axis",
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = OxyColor.FromRgb(220, 220, 220),
            MinorGridlineStyle = LineStyle.Dot,
            MinorGridlineColor = OxyColor.FromRgb(240, 240, 240),
            TicklineColor = OxyColors.Black
        });

        PlotView.Model = model;
    }
    private async void OnLoadFileClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Select a .pssession file"
            });
            //Console.WriteLine("File picked.");
            if (result == null) return;

            // Load using the actual file path
            var measurements = SimpleLoadSaveFunctions.LoadMeasurements(result.FullPath);
            
            // Clear previous curve info
            _curveInfoList.Clear();
            //Console.WriteLine("loaded");

            
            var model = new PlotModel 
            { 
                Title = Path.GetFileNameWithoutExtension(result.FileName),
                Background = OxyColors.White
            };
            
            // Configure legend
            model.Legends.Add(new Legend
            {
                LegendPosition = LegendPosition.TopRight,
                LegendPlacement = LegendPlacement.Inside,
                LegendBackground = OxyColor.FromAColor(200, OxyColors.White),
                LegendBorder = OxyColors.Black,
                LegendBorderThickness = 1,
                LegendPadding = 8,
                LegendMargin = 10
            });
            
            // Enable series to be toggled by clicking legend
            model.Series.CollectionChanged += (s, e) =>
            {
                foreach (var series in model.Series)
                {
                    series.TrackerFormatString = "{0}\n{1}: {2:0.###}\n{3}: {4:0.###}";
                }
            };
            
            model.Axes.Add(new LinearAxis 
            { 
                Position = AxisPosition.Bottom, 
                Title = "X-Axis",
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot
            });
            
            model.Axes.Add(new LinearAxis 
            { 
                Position = AxisPosition.Left, 
                Title = "Y-Axis",
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot
            });
            
            int seriesCount = 0;
            var colorPalette = new[] 
            { 
                OxyColors.Blue, OxyColors.Red, OxyColors.Green, 
                OxyColors.Orange, OxyColors.Purple, OxyColors.Brown,
                OxyColors.Cyan, OxyColors.Magenta, OxyColors.Olive
            };
            
            // Add curves to plot
            foreach (var measurement in measurements)
            {   
                if (measurement.SimpleCurveCollection.Count > 0)
                {
                    // Plot existing curves
                    int colorIndex = 0;
                    foreach (var curve in measurement.SimpleCurveCollection)
                    {
                        var lineSeries = new LineSeries 
                        { 
                            Title = curve.Title,
                            StrokeThickness = 2,
                            Color = colorPalette[colorIndex % colorPalette.Length],
                            IsVisible = true // Make it toggleable
                        };
                        
                        Console.WriteLine($"Adding curve: {curve.Title} with {curve.NDataPoints} points");
                        
                        for (int i = 0; i < curve.NDataPoints; i++)
                        {
                            double x = curve.XAxisValues[i];
                            double y = curve.YAxisValues[i];
                            lineSeries.Points.Add(new DataPoint(x, y));
                        }
                        
                        if (curve.NDataPoints > 0)
                        {
                            Console.WriteLine($"First point: X={curve.XAxisValues[0]}, Y={curve.YAxisValues[0]}");
                            Console.WriteLine($"Last point: X={curve.XAxisValues[curve.NDataPoints-1]}, Y={curve.YAxisValues[curve.NDataPoints-1]}");
                        }
                        
                        model.Series.Add(lineSeries);
                        seriesCount++;
                        
                        // Store curve info
                        _curveInfoList.Add(new CurveInfo
                        {
                            Title = curve.Title,
                            Measurement = measurement.Title,
                            DataPoints = curve.NDataPoints,
                            XAxisType = $"{curve.XAxisDataType} ({curve.XUnit})",
                            YAxisType = $"{curve.YAxisDataType} ({curve.YUnit})",
                            Color = colorPalette[colorIndex % colorPalette.Length]
                        });
                        
                        colorIndex++;
                    }
                                
                    // Update axis labels based on first curve
                    if (measurement.SimpleCurveCollection.Count > 0)
                    {
                        var firstCurve = measurement.SimpleCurveCollection[0];
                        model.Axes[0].Title = $"{firstCurve.XAxisDataType} ({firstCurve.XUnit})";
                        model.Axes[1].Title = $"{firstCurve.YAxisDataType} ({firstCurve.YUnit})";
                    }
                }
                else
                {
                    // Try to create curves from EIS or other raw data
                    Console.WriteLine($"No curves in {measurement.Title}, attempting to create Bode plot...");
                    
                    try
                    {
                        // Create impedance and phase curves
                        var impedanceCurves = measurement.NewSimpleCurve(DataArrayType.Frequency, DataArrayType.Z, "Impedance");
                        var phaseCurves = measurement.NewSimpleCurve(DataArrayType.Frequency, DataArrayType.Phase, "Phase");
                        
                        if (impedanceCurves != null && impedanceCurves.Count > 0)
                        {
                            // Clear default axes
                            model.Axes.Clear();
                            
                            // X-axis: log10(Frequency)
                            model.Axes.Add(new LinearAxis 
                            { 
                                Position = AxisPosition.Bottom, 
                                Title = "Frequency/Log10(Hz)",
                                MajorGridlineStyle = LineStyle.Solid,
                                MinorGridlineStyle = LineStyle.Dot,
                                Key = "FrequencyAxis"
                            });
                            
                            // Y-axis (left): log10(Z/Ω)
                            model.Axes.Add(new LinearAxis 
                            { 
                                Position = AxisPosition.Left, 
                                Title = "Log10(Z/Ω)",
                                MajorGridlineStyle = LineStyle.Solid,
                                MinorGridlineStyle = LineStyle.Dot,
                                Key = "ImpedanceAxis"
                            });
                            
                            // Y-axis (right): -Phase
                            model.Axes.Add(new LinearAxis 
                            { 
                                Position = AxisPosition.Right, 
                                Title = "-Phase/°",
                                MajorGridlineStyle = LineStyle.Solid,
                                MinorGridlineStyle = LineStyle.Dot,
                                Key = "PhaseAxis"
                            });
                            
                            // Add impedance curve (blue)
                            foreach (var curve in impedanceCurves)
                            {
                                var impedanceSeries = new LineSeries 
                                { 
                                    Title = "Log10(Z/Ω)",
                                    StrokeThickness = 2,
                                    Color = OxyColors.Blue,
                                    YAxisKey = "ImpedanceAxis",
                                    XAxisKey = "FrequencyAxis",
                                    IsVisible = true
                                };
                                
                                Console.WriteLine($"Adding impedance curve: {curve.Title} with {curve.NDataPoints} points");
                                
                                for (int i = 0; i < curve.NDataPoints; i++)
                                {
                                    double frequency = curve.XAxisValues[i];
                                    double Z = curve.YAxisValues[i];
                                    
                                    if (frequency > 0 && Z > 0)
                                    {
                                        double x = Math.Log10(frequency);
                                        double y = Math.Log10(Z);
                                        
                                        impedanceSeries.Points.Add(new DataPoint(x, y));
                                    }
                                }
                                
                                Console.WriteLine($"Added {impedanceSeries.Points.Count} impedance points");
                                model.Series.Add(impedanceSeries);
                                seriesCount++;
                                
                                // Store curve info
                                _curveInfoList.Add(new CurveInfo
                                {
                                    Title = "Log10(Z/Ω)",
                                    Measurement = measurement.Title,
                                    DataPoints = impedanceSeries.Points.Count,
                                    XAxisType = "Frequency/Log10(Hz)",
                                    YAxisType = "Log10(Z/Ω)",
                                    Color = OxyColors.Blue
                                });
                            }
                            
                            // Add phase curve (red)
                            if (phaseCurves != null && phaseCurves.Count > 0)
                            {
                                foreach (var curve in phaseCurves)
                                {
                                    var phaseSeries = new LineSeries 
                                    { 
                                        Title = "-Phase/°",
                                        StrokeThickness = 2,
                                        Color = OxyColors.Red,
                                        YAxisKey = "PhaseAxis",
                                        XAxisKey = "FrequencyAxis",
                                        IsVisible = true
                                    };
                                    
                                    Console.WriteLine($"Adding phase curve: {curve.Title} with {curve.NDataPoints} points");
                                    
                                    for (int i = 0; i < curve.NDataPoints; i++)
                                    {
                                        double frequency = curve.XAxisValues[i];
                                        double phase = curve.YAxisValues[i];
                                        
                                        if (frequency > 0)
                                        {
                                            double x = Math.Log10(frequency);
                                            phaseSeries.Points.Add(new DataPoint(x, phase));
                                        }
                                    }
                                    
                                    Console.WriteLine($"Added {phaseSeries.Points.Count} phase points");
                                    model.Series.Add(phaseSeries);
                                    seriesCount++;
                                    
                                    // Store curve info
                                    _curveInfoList.Add(new CurveInfo
                                    {
                                        Title = "-Phase/°",
                                        Measurement = measurement.Title,
                                        DataPoints = phaseSeries.Points.Count,
                                        XAxisType = "Frequency/Log10(Hz)",
                                        YAxisType = "-Phase/°",
                                        Color = OxyColors.Red
                                    });
                                }
                            }
                            
                            Console.WriteLine($"Created Bode plot");

                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Could not create Bode plot: {ex.Message}");
                    }
                }
            }
            
            Console.WriteLine($"Total series added: {seriesCount}");
            
            if (seriesCount > 0)
            {
                PlotView.Model = model;
                PlotView.InvalidatePlot(true);
            }
            else
            {
                await DisplayAlert("No Data", "No plottable curves found in the session file.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"An error occurred. Please ensure the file path is correct and file is valid.\n\nDetails: {ex.Message}", "OK");
            Console.WriteLine($"Exception: {ex}");
        }
    }

    private void OnLegendClicked(object sender, EventArgs e)
    {
        // Populate curve items before showing
        if (!LegendOverlay.IsVisible)
        {
            PopulateCurveItems();
        }
        
        // Toggle overlay and panel visibility
        bool isVisible = !LegendOverlay.IsVisible;
        LegendOverlay.IsVisible = isVisible;
        LegendPanel.IsVisible = isVisible;
    }

    private void OnOverlayTapped(object sender, EventArgs e)
    {
        // Hide all overlay panels when tapped
        LegendOverlay.IsVisible = false;
        LegendPanel.IsVisible = false;
        GraphSettingsPanel.IsVisible = false;
        CurveSettingsPanel.IsVisible = false;
    }

    private void OnGraphSettingsClicked(object sender, EventArgs e)
    {
        // Show graph settings overlay
        LegendOverlay.IsVisible = true;
        GraphSettingsPanel.IsVisible = true;
        
        // Update checkboxes to reflect current state
        ShowGridCheckBox.IsChecked = _showGrid;
        SmartScalingCheckBox.IsChecked = _smartScaling;
        ShowSymbolsCheckBox.IsChecked = _showSymbols;
    }

    private void OnCloseGraphSettings(object sender, EventArgs e)
    {
        LegendOverlay.IsVisible = false;
        GraphSettingsPanel.IsVisible = false;
    }

    private void OnShowGridChanged(object sender, CheckedChangedEventArgs e)
    {
        _showGrid = e.Value;
        UpdatePlotGridlines();
    }

    private void OnSmartScalingChanged(object sender, CheckedChangedEventArgs e)
    {
        _smartScaling = e.Value;
        UpdatePlotScaling();
    }

    private void OnShowSymbolsChanged(object sender, CheckedChangedEventArgs e)
    {
        _showSymbols = e.Value;
        UpdatePlotSymbols();
    }

    private void UpdatePlotGridlines()
    {
        if (PlotView?.Model?.Axes == null) return;

        foreach (var axis in PlotView.Model.Axes)
        {
            if (_showGrid)
            {
                axis.MajorGridlineStyle = LineStyle.Solid;
                axis.MajorGridlineColor = OxyColor.FromRgb(220, 220, 220);
                axis.MinorGridlineStyle = LineStyle.Dot;
                axis.MinorGridlineColor = OxyColor.FromRgb(240, 240, 240);
            }
            else
            {
                axis.MajorGridlineStyle = LineStyle.None;
                axis.MinorGridlineStyle = LineStyle.None;
            }
        }

        PlotView.InvalidatePlot(true);
    }

    private void UpdatePlotScaling()
    {
        if (PlotView?.Model?.Axes == null) return;

        foreach (var axis in PlotView.Model.Axes)
        {
            if (axis is LinearAxis linearAxis)
            {
                if (_smartScaling)
                {
                    linearAxis.Minimum = double.NaN; // Auto-scale
                    linearAxis.Maximum = double.NaN;
                }
                // If not smart scaling, keep current bounds (manual control would be added later)
            }
        }

        PlotView.InvalidatePlot(true);
    }

    private void UpdatePlotSymbols()
    {
        if (PlotView?.Model?.Series == null) return;

        foreach (var series in PlotView.Model.Series)
        {
            if (series is LineSeries lineSeries)
            {
                if (_showSymbols)
                {
                    lineSeries.MarkerType = MarkerType.Circle;
                    lineSeries.MarkerSize = 4;
                    lineSeries.MarkerFill = lineSeries.Color;
                    lineSeries.MarkerStroke = lineSeries.Color;
                }
                else
                {
                    lineSeries.MarkerType = MarkerType.None;
                }
            }
        }

        PlotView.InvalidatePlot(true);
    }

    private void OnCurveSettingsClicked(object sender, EventArgs e)
    {
        // Show curve settings overlay
        LegendOverlay.IsVisible = true;
        CurveSettingsPanel.IsVisible = true;
        UpdatePeakCountLabel();
    }

    private void OnCloseCurveSettings(object sender, EventArgs e)
    {
        LegendOverlay.IsVisible = false;
        CurveSettingsPanel.IsVisible = false;
    }

    private void OnDetectPeaksClicked(object sender, EventArgs e)
    {
        if (PlotView?.Model?.Series == null || PlotView.Model.Series.Count == 0)
        {
            PeakCountLabel.Text = "No curves to analyze";
            return;
        }

        if (PlotView.Model.Axes.Count < 2)
        {
            PeakCountLabel.Text = "Cannot detect peaks: insufficient axes";
            return;
        }

        // Clear existing peak annotations
        _peakAnnotations.Clear();
        PlotView.Model.Annotations.Clear();

        int totalExtremes = 0;

        // Get axis bounds for boundary checking
        var xAxis = PlotView.Model.Axes.FirstOrDefault(a => a.Position == AxisPosition.Bottom);
        var yAxis = PlotView.Model.Axes.FirstOrDefault(a => a.Position == AxisPosition.Left);

        if (xAxis == null || yAxis == null)
        {
            PeakCountLabel.Text = "Cannot detect peaks: axes not found";
            return;
        }

        double xMin = xAxis.ActualMinimum;
        double xMax = xAxis.ActualMaximum;
        double yMin = yAxis.ActualMinimum;
        double yMax = yAxis.ActualMaximum;

        // Calculate margins for label positioning (10% of range)
        double xRange = xMax - xMin;
        double yRange = yMax - yMin;
        double xMargin = xRange * 0.1;
        double yMargin = yRange * 0.1;

        foreach (var series in PlotView.Model.Series)
        {
            if (series is LineSeries lineSeries && lineSeries.IsVisible && lineSeries.Points.Count > 0)
            {
                var extremes = DetectExtremes(lineSeries);
                
                foreach (var extreme in extremes)
                {
                    totalExtremes++;

                    // Determine label position to keep it within bounds
                    var textVerticalAlignment = OxyPlot.VerticalAlignment.Bottom;
                    var textHorizontalAlignment = OxyPlot.HorizontalAlignment.Center;

                    // Adjust vertical alignment based on position in plot
                    if (extreme.IsMaximum)
                    {
                        // For maxima, check if there's room above
                        if (extreme.Point.Y > yMax - yMargin)
                        {
                            // Too close to top, position label below
                            textVerticalAlignment = OxyPlot.VerticalAlignment.Top;
                        }
                        else
                        {
                            // Room above, position label above
                            textVerticalAlignment = OxyPlot.VerticalAlignment.Bottom;
                        }
                    }
                    else
                    {
                        // For minima, check if there's room below
                        if (extreme.Point.Y < yMin + yMargin)
                        {
                            // Too close to bottom, position label above
                            textVerticalAlignment = OxyPlot.VerticalAlignment.Bottom;
                        }
                        else
                        {
                            // Room below, position label below
                            textVerticalAlignment = OxyPlot.VerticalAlignment.Top;
                        }
                    }

                    // Adjust horizontal alignment based on position
                    if (extreme.Point.X < xMin + xMargin)
                    {
                        // Too close to left, align label to right of point
                        textHorizontalAlignment = OxyPlot.HorizontalAlignment.Left;
                    }
                    else if (extreme.Point.X > xMax - xMargin)
                    {
                        // Too close to right, align label to left of point
                        textHorizontalAlignment = OxyPlot.HorizontalAlignment.Right;
                    }
                    else
                    {
                        // Centered is fine
                        textHorizontalAlignment = OxyPlot.HorizontalAlignment.Center;
                    }

                    // Create text annotation with background box
                    var textAnnotation = new OxyPlot.Annotations.TextAnnotation
                    {
                        Text = $"{(extreme.IsMaximum ? "MAX" : "MIN")}\n({extreme.Point.X:F3}, {extreme.Point.Y:F3})",
                        TextPosition = extreme.Point,
                        TextVerticalAlignment = textVerticalAlignment,
                        TextHorizontalAlignment = textHorizontalAlignment,
                        Background = OxyColor.FromArgb(230, 255, 255, 255),
                        Stroke = extreme.IsMaximum ? OxyColors.Red : OxyColors.Blue,
                        StrokeThickness = 1.5,
                        FontSize = 10,
                        FontWeight = OxyPlot.FontWeights.Bold,
                        Padding = new OxyThickness(4, 2, 4, 2),
                        Layer = OxyPlot.Annotations.AnnotationLayer.AboveSeries
                    };

                    // Add point marker annotation
                    var pointAnnotation = new OxyPlot.Annotations.PointAnnotation
                    {
                        X = extreme.Point.X,
                        Y = extreme.Point.Y,
                        Shape = MarkerType.Circle,
                        Size = 6,
                        Fill = extreme.IsMaximum ? OxyColors.Red : OxyColors.Blue,
                        Stroke = extreme.IsMaximum ? OxyColors.DarkRed : OxyColors.DarkBlue,
                        StrokeThickness = 2,
                        Layer = OxyPlot.Annotations.AnnotationLayer.AboveSeries
                    };

                    _peakAnnotations.Add(textAnnotation);
                    _peakAnnotations.Add(pointAnnotation);
                    PlotView.Model.Annotations.Add(textAnnotation);
                    PlotView.Model.Annotations.Add(pointAnnotation);
                }
            }
        }

        PlotView.InvalidatePlot(true);
        PeakCountLabel.Text = $"{totalExtremes} extreme{(totalExtremes != 1 ? "s" : "")} detected";
    }

    private List<(DataPoint Point, bool IsMaximum)> DetectExtremes(LineSeries series)
    {
        var extremes = new List<(DataPoint Point, bool IsMaximum)>();
        var points = series.Points;

        if (points.Count < 3) return extremes;

        // Calculate statistics for filtering
        var allYValues = points.Select(p => p.Y).OrderBy(y => y).ToList();
        var median = allYValues[allYValues.Count / 2];
        var q1 = allYValues[allYValues.Count / 4];
        var q3 = allYValues[(3 * allYValues.Count) / 4];

        // Detect both maxima and minima
        for (int i = 1; i < points.Count - 1; i++)
        {
            var prev = points[i - 1];
            var current = points[i];
            var next = points[i + 1];

            // Check if current point is a local maximum
            if (current.Y > prev.Y && current.Y > next.Y)
            {
                // Filter: peak should be in upper half (above median)
                if (current.Y > median)
                {
                    extremes.Add((current, true)); // Maximum
                }
            }
            // Check if current point is a local minimum
            else if (current.Y < prev.Y && current.Y < next.Y)
            {
                // Filter: trough should be in lower half (below median)
                if (current.Y < median)
                {
                    extremes.Add((current, false)); // Minimum
                }
            }
        }

        return extremes;
    }

    private void OnRemovePeakLabelsClicked(object sender, EventArgs e)
    {
        if (PlotView?.Model?.Annotations == null) return;

        _peakAnnotations.Clear();
        PlotView.Model.Annotations.Clear();
        PlotView.InvalidatePlot(true);
        PeakCountLabel.Text = "No peaks detected";
    }

    private void UpdatePeakCountLabel()
    {
        if (_peakAnnotations.Count == 0)
        {
            PeakCountLabel.Text = "No peaks detected";
        }
        else
        {
            PeakCountLabel.Text = $"{_peakAnnotations.Count} peak{(_peakAnnotations.Count != 1 ? "s" : "")} detected";
        }
    }

    private void PopulateCurveItems()
    {
        CurveItemsContainer.Clear();

        if (_curveInfoList.Count == 0)
        {
            var noDataLabel = new Label
            {
                Text = "No curves loaded",
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 20)
            };
            CurveItemsContainer.Add(noDataLabel);
            return;
        }

        int curveIndex = 0;
        foreach (var curveInfo in _curveInfoList)
        {
            int currentIndex = curveIndex;
            
            // Create expandable frame for each curve
            var frame = new Frame
            {
                BorderColor = Colors.LightGray,
                CornerRadius = 5,
                Padding = 0,
                HasShadow = false,
                BackgroundColor = Colors.Transparent
            };

            var mainGrid = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Auto }
                }
            };

            // Header with arrow and title
            var headerGrid = new Grid
            {
                BackgroundColor = Color.FromRgba(240, 240, 240, 255),
                Padding = new Thickness(12, 8),
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = new GridLength(30) },
                    new ColumnDefinition { Width = new GridLength(30) },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = new GridLength(40) }
                }
            };

            // Color indicator
            var colorBox = new BoxView
            {
                Color = Color.FromRgba(
                    curveInfo.Color.R,
                    curveInfo.Color.G,
                    curveInfo.Color.B,
                    curveInfo.Color.A),
                WidthRequest = 20,
                HeightRequest = 20,
                CornerRadius = 3,
                VerticalOptions = LayoutOptions.Center
            };
            headerGrid.Add(colorBox, 0, 0);

            // Arrow icon
            var arrow = new Label
            {
                Text = "▶",
                FontSize = 12,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center
            };
            headerGrid.Add(arrow, 1, 0);

            // Curve title
            var titleLabel = new Label
            {
                Text = curveInfo.Title,
                FontAttributes = FontAttributes.Bold,
                VerticalOptions = LayoutOptions.Center
            };
            headerGrid.Add(titleLabel, 2, 0);

            // Eye button for visibility toggle
            var eyeButton = new Label
            {
                Text = curveInfo.IsVisible ? "👁" : "👁‍🗨",
                FontSize = 20,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center
            };
            headerGrid.Add(eyeButton, 3, 0);

            // Details panel (initially hidden)
            var detailsPanel = new VerticalStackLayout
            {
                Padding = new Thickness(12),
                Spacing = 4,
                IsVisible = false,
                BackgroundColor = Colors.White
            };

            detailsPanel.Add(new Label { Text = $"Measurement: {curveInfo.Measurement}" });
            detailsPanel.Add(new Label { Text = $"Data Points: {curveInfo.DataPoints}" });
            detailsPanel.Add(new Label { Text = $"X-Axis: {curveInfo.XAxisType}" });
            detailsPanel.Add(new Label { Text = $"Y-Axis: {curveInfo.YAxisType}" });

            mainGrid.Add(headerGrid, 0, 0);
            mainGrid.Add(detailsPanel, 0, 1);

            // Set initial frame opacity based on visibility state
            frame.Opacity = curveInfo.IsVisible ? 1.0 : 0.4;

            // Add tap gesture to toggle expansion (only on the left part, not eye button)
            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += (s, e) =>
            {
                detailsPanel.IsVisible = !detailsPanel.IsVisible;
                arrow.Text = detailsPanel.IsVisible ? "▼" : "▶";
            };
            
            // Add the same tap gesture to color box, arrow, and title
            colorBox.GestureRecognizers.Add(tapGesture);
            
            var arrowTap = new TapGestureRecognizer();
            arrowTap.Tapped += (s, e) =>
            {
                detailsPanel.IsVisible = !detailsPanel.IsVisible;
                arrow.Text = detailsPanel.IsVisible ? "▼" : "▶";
            };
            arrow.GestureRecognizers.Add(arrowTap);
            
            var titleTap = new TapGestureRecognizer();
            titleTap.Tapped += (s, e) =>
            {
                detailsPanel.IsVisible = !detailsPanel.IsVisible;
                arrow.Text = detailsPanel.IsVisible ? "▼" : "▶";
            };
            titleLabel.GestureRecognizers.Add(titleTap);

            // Add separate tap gesture for eye button
            var eyeTapGesture = new TapGestureRecognizer();
            eyeTapGesture.Tapped += (s, e) =>
            {
                if (PlotView?.Model?.Series != null && currentIndex < PlotView.Model.Series.Count)
                {
                    var series = PlotView.Model.Series[currentIndex];
                    series.IsVisible = !series.IsVisible;
                    
                    // Update CurveInfo visibility state
                    curveInfo.IsVisible = series.IsVisible;
                    
                    // Update frame opacity and eye icon
                    if (series.IsVisible)
                    {
                        frame.Opacity = 1.0;
                        eyeButton.Text = "👁";
                    }
                    else
                    {
                        frame.Opacity = 0.4;
                        eyeButton.Text = "👁‍🗨";
                    }
                    
                    PlotView.InvalidatePlot(true);
                }
            };
            eyeButton.GestureRecognizers.Add(eyeTapGesture);

            frame.Content = mainGrid;
            CurveItemsContainer.Add(frame);
            curveIndex++;
        }
    }
}

public class CurveInfo
{
    public string Title { get; set; } = string.Empty;
    public string Measurement { get; set; } = string.Empty;
    public int DataPoints { get; set; }
    public string XAxisType { get; set; } = string.Empty;
    public string YAxisType { get; set; } = string.Empty;
    public OxyColor Color { get; set; }
    public bool IsVisible { get; set; } = true;
}