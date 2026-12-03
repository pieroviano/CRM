using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using Windows.UI;

namespace CRM.CustomControls
{
    /// <summary>
    /// Table for a DataView built from core controls: a header row (tap opens the filter flyout of the column)
    /// above a ListView of rows. Filters are applied through DataView.RowFilter.
    /// </summary>
    public sealed class TableControl : UserControl
    {
        #region Dependency properties

        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            nameof(ItemsSource), typeof(object), typeof(TableControl),
            new PropertyMetadata(null, (d, e) => ((TableControl)d).OnItemsSourceChanged()));

        public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
            nameof(SelectedItem), typeof(object), typeof(TableControl),
            new PropertyMetadata(null, (d, e) => ((TableControl)d).OnSelectedItemChanged()));

        public static readonly DependencyProperty IgnorableColumnsProperty = DependencyProperty.Register(
            nameof(IgnorableColumns), typeof(string), typeof(TableControl),
            new PropertyMetadata("", (d, e) => ((TableControl)d).Rebuild()));

        public static readonly DependencyProperty BoldRowColumnProperty = DependencyProperty.Register(
            nameof(BoldRowColumn), typeof(string), typeof(TableControl),
            new PropertyMetadata("", (d, e) => ((TableControl)d).Rebuild()));

        public static readonly DependencyProperty LeadingColumnTemplateSelectorProperty = DependencyProperty.Register(
            nameof(LeadingColumnTemplateSelector), typeof(DataTemplateSelector), typeof(TableControl),
            new PropertyMetadata(null, (d, e) => ((TableControl)d).Rebuild()));

        public static readonly DependencyProperty LeadingColumnCommandProperty = DependencyProperty.Register(
            nameof(LeadingColumnCommand), typeof(ICommand), typeof(TableControl), new PropertyMetadata(null));

        public static readonly DependencyProperty DoubleTapCommandProperty = DependencyProperty.Register(
            nameof(DoubleTapCommand), typeof(ICommand), typeof(TableControl), new PropertyMetadata(null));

        /// <summary>The rows; filters are applied to this view's RowFilter.</summary>
        public DataView? ItemsSource
        {
            get { return (DataView?)GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        /// <summary>The selected row as the original DataRowView.</summary>
        public object? SelectedItem
        {
            get { return GetValue(SelectedItemProperty); }
            set { SetValue(SelectedItemProperty, value); }
        }

        /// <summary>Comma separated names of columns that are not shown.</summary>
        public string IgnorableColumns
        {
            get { return (string)GetValue(IgnorableColumnsProperty); }
            set { SetValue(IgnorableColumnsProperty, value); }
        }

        /// <summary>Name of a boolean column; rows where it is true are shown in bold.</summary>
        public string BoldRowColumn
        {
            get { return (string)GetValue(BoldRowColumnProperty); }
            set { SetValue(BoldRowColumnProperty, value); }
        }

        /// <summary>Optional first column; the template is chosen per row (item = DataRowView).</summary>
        public DataTemplateSelector? LeadingColumnTemplateSelector
        {
            get { return (DataTemplateSelector?)GetValue(LeadingColumnTemplateSelectorProperty); }
            set { SetValue(LeadingColumnTemplateSelectorProperty, value); }
        }

        /// <summary>Executed with the row (DataRowView) when a cell of the leading column is tapped.</summary>
        public ICommand? LeadingColumnCommand
        {
            get { return (ICommand?)GetValue(LeadingColumnCommandProperty); }
            set { SetValue(LeadingColumnCommandProperty, value); }
        }

        /// <summary>Executed with the selected row when a row is double tapped.</summary>
        public ICommand? DoubleTapCommand
        {
            get { return (ICommand?)GetValue(DoubleTapCommandProperty); }
            set { SetValue(DoubleTapCommandProperty, value); }
        }

        public event EventHandler? RowDoubleTapped;

        #endregion // Dependency properties

        private const double LeadingColumnWidth = 40;
        private const string DateFormat = "dd.MM.yyyy HH:mm:ss";
        private const string FilterDateFormat = "MM/dd/yyyy HH:mm:ss"; // format DataView expressions expect

        private readonly Dictionary<string, string?> filters = new Dictionary<string, string?>();
        private readonly Dictionary<string, Border> headerCells = new Dictionary<string, Border>();
        private readonly StackPanel headerPanel = new StackPanel { Orientation = Orientation.Horizontal };
        private readonly ListView list = new ListView { SelectionMode = ListViewSelectionMode.Single };
        private DataView? attachedView;
        private bool suppressSelection;

        private static readonly Brush unfilteredBrush = new SolidColorBrush(Color.FromArgb(255, 235, 235, 235));
        private static readonly Brush filteredBrush = new LinearGradientBrush
        {
            StartPoint = new global::Windows.Foundation.Point(0, 0),
            EndPoint = new global::Windows.Foundation.Point(0, 1),
            GradientStops =
            {
                new GradientStop { Color = Color.FromArgb(0, 251, 189, 33), Offset = 0 },
                new GradientStop { Color = Color.FromArgb(255, 251, 189, 33), Offset = 1 }
            }
        };

        public TableControl()
        {
            var layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.Children.Add(headerPanel);
            Grid.SetRow(list, 1);
            layout.Children.Add(list);
            Content = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                HorizontalScrollMode = ScrollMode.Enabled,
                VerticalScrollMode = ScrollMode.Disabled,
                Content = layout
            };
            list.SelectionChanged += List_SelectionChanged;
            list.DoubleTapped += (s, e) =>
            {
                RowDoubleTapped?.Invoke(this, EventArgs.Empty);
                DoubleTapCommand?.Execute(SelectedItem);
            };
        }

        #region Building the table

        private void OnItemsSourceChanged()
        {
            attachedView = ItemsSource;
            if (attachedView != null && filters.Values.Any(f => f != null))
            {
                try // carry filters over to a reloaded view
                {
                    attachedView.RowFilter = BuildFilterTerm();
                }
                catch { }
            }
            Rebuild();
        }

        private List<DataColumn> VisibleColumns()
        {
            if (attachedView?.Table == null)
            {
                return new List<DataColumn>();
            }
            var ignored = IgnorableColumns.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return attachedView.Table.Columns.Cast<DataColumn>().Where(c => !ignored.Contains(c.ColumnName)).ToList();
        }

        private static string FormatValue(object? value)
        {
            if (value == null || value is DBNull)
            {
                return "";
            }
            return value is DateTime dt ? dt.ToString(DateFormat, CultureInfo.InvariantCulture) : value.ToString() ?? "";
        }

        private void Rebuild()
        {
            suppressSelection = true;
            try
            {
                headerPanel.Children.Clear();
                headerCells.Clear();
                list.Items.Clear();
                SelectedItem = null;

                DataView? view = attachedView;
                var columns = VisibleColumns();
                if (view == null || columns.Count == 0)
                {
                    return;
                }

                var rows = view.Cast<DataRowView>().ToList();
                bool leading = LeadingColumnTemplateSelector != null;
                var widths = columns.ToDictionary(c => c.ColumnName, c =>
                {
                    int chars = rows.Take(200).Select(r => FormatValue(r[c.ColumnName]).Length).DefaultIfEmpty(0).Max();
                    chars = Math.Max(chars, c.ColumnName.Length);
                    return (double)Math.Clamp(chars * 8 + 24, 60, 320);
                });

                if (leading)
                {
                    headerPanel.Children.Add(new Border { Width = LeadingColumnWidth, Background = unfilteredBrush });
                }
                foreach (DataColumn c in columns)
                {
                    var cell = new Border
                    {
                        Width = widths[c.ColumnName],
                        Padding = new Thickness(6, 4, 6, 4),
                        Background = unfilteredBrush,
                        BorderBrush = new SolidColorBrush(Colors.Gray),
                        BorderThickness = new Thickness(0, 0, 1, 1),
                        Child = new TextBlock { Text = c.ColumnName, FontWeight = Microsoft.UI.Text.FontWeights.Bold, TextTrimming = TextTrimming.CharacterEllipsis }
                    };
                    string name = c.ColumnName;
                    cell.Tapped += (s, e) => ShowFilterFlyout(name, cell);
                    cell.RightTapped += (s, e) => ShowFilterFlyout(name, cell);
                    headerCells[name] = cell;
                    headerPanel.Children.Add(cell);
                }
                UpdateHeaderStates();

                foreach (DataRowView drv in rows)
                {
                    var panel = new StackPanel { Orientation = Orientation.Horizontal };
                    if (leading)
                    {
                        var cc = new ContentControl
                        {
                            Width = LeadingColumnWidth,
                            Background = new SolidColorBrush(Colors.Transparent),
                            ContentTemplateSelector = LeadingColumnTemplateSelector,
                            Content = drv,
                            HorizontalContentAlignment = HorizontalAlignment.Center,
                            VerticalContentAlignment = VerticalAlignment.Center
                        };
                        cc.Tapped += (s, e) =>
                        {
                            SelectedItem = drv; // select the row before running the command
                            LeadingColumnCommand?.Execute(drv);
                        };
                        panel.Children.Add(cc);
                    }
                    bool bold = IsBold(drv);
                    foreach (DataColumn c in columns)
                    {
                        panel.Children.Add(new TextBlock
                        {
                            Text = FormatValue(drv[c.ColumnName]),
                            Width = widths[c.ColumnName],
                            Padding = new Thickness(6, 0, 6, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            FontWeight = bold ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Normal
                        });
                    }
                    list.Items.Add(new ListViewItem { Content = panel, Tag = drv, Padding = new Thickness(0), MinHeight = 28 });
                }
            }
            finally
            {
                suppressSelection = false;
            }
        }

        private bool IsBold(DataRowView drv)
        {
            string col = BoldRowColumn;
            return col.Length > 0 && drv.DataView.Table!.Columns.Contains(col) && drv[col] is bool b && b;
        }

        private void List_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (suppressSelection)
            {
                return;
            }
            suppressSelection = true;
            try
            {
                SelectedItem = (list.SelectedItem as ListViewItem)?.Tag;
            }
            finally
            {
                suppressSelection = false;
            }
        }

        private void OnSelectedItemChanged()
        {
            if (suppressSelection)
            {
                return;
            }
            suppressSelection = true;
            try
            {
                list.SelectedItem = list.Items.OfType<ListViewItem>().FirstOrDefault(i => ReferenceEquals(i.Tag, SelectedItem));
            }
            finally
            {
                suppressSelection = false;
            }
        }

        #endregion // Building the table

        #region Filtering

        private string BuildFilterTerm()
        {
            string filterTerm = "";
            foreach (string key in filters.Keys)
            {
                if (filters[key] != null)
                {
                    if (filterTerm.Length > 0)
                    {
                        filterTerm += " AND ";
                    }
                    filterTerm += "[" + key + "]" + filters[key];
                }
            }
            return filterTerm;
        }

        private void ApplyFilterTerms()
        {
            if (attachedView != null)
            {
                attachedView.RowFilter = BuildFilterTerm();
            }
            Rebuild();
        }

        private void ApplyFilter(string columnName, string filterTerm)
        {
            string? previous = filters.GetValueOrDefault(columnName);
            filters[columnName] = filterTerm;
            try
            {
                ApplyFilterTerms();
            }
            catch
            {
                filters[columnName] = previous;
                Notifier.ShowMessage("The entered filter is invalid.\nPlease check the operator and quotation marks.", "Filter is invalid");
            }
        }

        private void ClearAllFilters()
        {
            filters.Clear();
            ApplyFilterTerms();
        }

        private void ClearSelectedFilter(string columnName)
        {
            filters[columnName] = null;
            ApplyFilterTerms();
        }

        private void UpdateHeaderStates()
        {
            foreach (var kv in headerCells)
            {
                kv.Value.Background = filters.GetValueOrDefault(kv.Key) != null ? filteredBrush : unfilteredBrush;
            }
        }

        private enum ColumnKind { String, Date, Boolean, Numeric }

        private ColumnKind KindOf(string columnName)
        {
            Type t = attachedView!.Table!.Columns[columnName]!.DataType;
            if (t == typeof(string)) return ColumnKind.String;
            if (t == typeof(DateTime) || t == typeof(DateTimeOffset)) return ColumnKind.Date;
            if (t == typeof(bool)) return ColumnKind.Boolean;
            return ColumnKind.Numeric;
        }

        private static string DateLiteral(DateTime dt) => "#" + dt.ToString(FilterDateFormat, CultureInfo.InvariantCulture) + "#";

        #endregion // Filtering

        #region Filter flyout

        private static Button FlyoutButton(string text, Action onClick)
        {
            var b = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Stretch, Height = 24 };
            b.Click += (s, e) => onClick();
            return b;
        }

        private void ShowFilterFlyout(string columnName, FrameworkElement anchor)
        {
            if (attachedView?.Table == null)
            {
                return;
            }
            var flyout = new Flyout();
            var panel = new StackPanel { Spacing = 6, Width = 240 };
            flyout.Content = panel;

            panel.Children.Add(FlyoutButton("Sort ascending", () => { flyout.Hide(); Sort(columnName, "ASC"); }));
            panel.Children.Add(FlyoutButton("Sort descending", () => { flyout.Hide(); Sort(columnName, "DESC"); }));
            panel.Children.Add(FlyoutButton("Clear all filters", () => { flyout.Hide(); ClearAllFilters(); }));
            panel.Children.Add(FlyoutButton("Delete this filter", () => { flyout.Hide(); ClearSelectedFilter(columnName); }));

            ColumnKind kind = KindOf(columnName);
            if (kind == ColumnKind.Date)
            {
                AddDateFilter(panel, flyout, columnName);
            }
            else
            {
                AddTextFilter(panel, flyout, columnName, kind);
            }

            Button? selectItems = null;
            selectItems = FlyoutButton("Select items", () =>
            {
                panel.Children.Remove(selectItems!);
                AddItemSelection(panel, flyout, columnName, kind);
            });
            panel.Children.Add(selectItems);

            flyout.ShowAt(anchor);
        }

        private void Sort(string columnName, string direction)
        {
            attachedView!.Sort = "[" + columnName + "] " + direction;
            Rebuild();
        }

        private void AddTextFilter(StackPanel panel, Flyout flyout, string columnName, ColumnKind kind)
        {
            var tb = new TextBox();
            panel.Children.Add(tb);
            panel.Children.Add(FlyoutButton("Apply filter", () =>
            {
                string quotes = kind == ColumnKind.String ? "'" : "";
                string expr = (kind == ColumnKind.String ? "LIKE " : "= ") + quotes + tb.Text + quotes;
                flyout.Hide();
                ApplyFilter(columnName, expr);
            }));
        }

        private void AddDateFilter(StackPanel panel, Flyout flyout, string columnName)
        {
            var start = new CalendarDatePicker { PlaceholderText = "Start", HorizontalAlignment = HorizontalAlignment.Stretch };
            var end = new CalendarDatePicker { PlaceholderText = "End", HorizontalAlignment = HorizontalAlignment.Stretch };
            start.DateChanged += (s, e) =>
            {
                if (start.Date != null && (end.Date == null || start.Date > end.Date))
                {
                    end.Date = start.Date;
                }
            };
            end.DateChanged += (s, e) =>
            {
                if (end.Date != null && (start.Date == null || end.Date < start.Date))
                {
                    start.Date = end.Date;
                }
            };
            panel.Children.Add(start);
            panel.Children.Add(end);
            panel.Children.Add(FlyoutButton("Apply filter", () =>
            {
                flyout.Hide();
                if (start.Date == null || end.Date == null)
                {
                    Notifier.ShowMessage("Please define start and end date.");
                    return;
                }
                ApplyFilter(columnName, " >=" + DateLiteral(start.Date.Value.Date) + " AND [" + columnName + "] <" + DateLiteral(end.Date.Value.Date.AddDays(1)));
            }));
        }

        private void AddItemSelection(StackPanel panel, Flyout flyout, string columnName, ColumnKind kind)
        {
            var values = attachedView!.Table!.AsEnumerable().Select(r => r[columnName]).Distinct().ToList();
            var ordered = kind == ColumnKind.Numeric || kind == ColumnKind.Date
                ? values.Where(v => !(v is DBNull)).OrderBy(v => v).ToList()
                : values.OrderBy(v => FormatValue(v), StringComparer.CurrentCulture).ToList();

            var all = new CheckBox { Content = "All", IsChecked = true };
            var boxes = new List<(CheckBox Box, object Value)>();
            var items = new StackPanel();
            items.Children.Add(all);
            foreach (object v in ordered)
            {
                var cb = new CheckBox { Content = FormatValue(v), IsChecked = true };
                cb.Click += (s, e) =>
                {
                    if (cb.IsChecked != true)
                    {
                        all.IsChecked = false;
                    }
                };
                boxes.Add((cb, v));
                items.Children.Add(cb);
            }
            all.Click += (s, e) =>
            {
                foreach (var b in boxes)
                {
                    b.Box.IsChecked = all.IsChecked == true;
                }
            };
            panel.Children.Add(new ScrollViewer { Content = items, MaxHeight = 200 });
            panel.Children.Add(FlyoutButton("Apply filter", () =>
            {
                var literals = boxes.Where(b => b.Box.IsChecked == true).Select(b => Literal(b.Value, kind));
                flyout.Hide();
                ApplyFilter(columnName, "IN (" + string.Join(",", literals) + ")");
            }));
        }

        private static string Literal(object value, ColumnKind kind)
        {
            switch (kind)
            {
                case ColumnKind.String:
                    return "'" + FormatValue(value).Replace("'", "''") + "'";
                case ColumnKind.Date:
                    return DateLiteral((DateTime)value);
                default:
                    return FormatValue(value);
            }
        }

        #endregion // Filter flyout
    }
}
