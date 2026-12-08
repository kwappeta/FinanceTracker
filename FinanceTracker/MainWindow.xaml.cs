using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LiveCharts;
using LiveCharts.Wpf;
using MongoDB.Driver;

namespace FinanceTracker
{
    public partial class MainWindow : Window
    {
        private readonly DbContext _db = new DbContext();

        private readonly Dictionary<string, SolidColorBrush> _categoryColors = new()
        {
            { "Продукты", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2196F3")) },
            { "Еда", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F44336")) },
            { "Транспорт", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9800")) },
            { "Красота и уход", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EC407A")) },
            { "Одежда", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#AB47BC")) },
            { "Развлечения", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#26A69A")) },
            { "Учеба", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5C6BC0")) },
            { "Здоровье", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#66BB6A")) },
            { "Расходы", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFC107")) },
            { "Разное", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8D6E63")) }
        };

        public MainWindow()
        {
            InitializeComponent();
            DpDate.SelectedDate = DateTime.Now;
            EnsurePreviousMonthDemoData();
            LoadData();
        }

        private SolidColorBrush GetCategoryBrush(string category)
        {
            if (_categoryColors.TryGetValue(category, out var brush))
                return brush;

            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D87093"));
        }

        private void EnsurePreviousMonthDemoData()
        {
            try
            {
                var expenses = _db.Transactions.Find(t => t.Type == "expense").ToList();
                if (!expenses.Any()) return;

                var latestDate = expenses.Max(t => t.Date);
                var currentMonthStart = new DateTime(latestDate.Year, latestDate.Month, 1);
                var prevMonthStart = currentMonthStart.AddMonths(-1);

                bool hasPrevMonth = expenses.Any(t => t.Date >= prevMonthStart && t.Date < currentMonthStart);
                if (!hasPrevMonth)
                {
                    var demoPrevExpenses = new List<Transaction>
                    {
                        new Transaction
                        {
                            Title = "Закупка продуктов (прошлый мес.)",
                            Amount = 60.00m,
                            Type = "expense",
                            Category = "Продукты",
                            Date = prevMonthStart.AddDays(10).AddHours(14),
                            Note = "Прошлый месяц"
                        },
                        new Transaction
                        {
                            Title = "Обеды и кофе (прошлый мес.)",
                            Amount = 25.00m,
                            Type = "expense",
                            Category = "Еда",
                            Date = prevMonthStart.AddDays(15).AddHours(13),
                            Note = "Прошлый месяц"
                        },
                        new Transaction
                        {
                            Title = "Такси и транспорт (прошлый мес.)",
                            Amount = 18.00m,
                            Type = "expense",
                            Category = "Транспорт",
                            Date = prevMonthStart.AddDays(20).AddHours(18),
                            Note = "Прошлый месяц"
                        }
                    };

                    _db.Transactions.InsertMany(demoPrevExpenses);
                }
            }
            catch
            {
                // Ошибки подключения обработаются в LoadData()
            }
        }

        private void LoadData()
        {
            try
            {
                var list = _db.Transactions
                              .Find(_ => true)
                              .SortByDescending(t => t.Date)
                              .ToList();

                GridTransactions.ItemsSource = list;

                var income = list.Where(t => t.Type == "income").Sum(t => t.Amount);
                var expense = list.Where(t => t.Type == "expense").Sum(t => t.Amount);

                LblTotalIncome.Text = $"Доходы: {income:N2} руб.";
                LblTotalExpense.Text = $"Расходы: {expense:N2} руб.";
                LblBalance.Text = $"Баланс: {income - expense:N2} руб.";

                LoadPieChart(list);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadPieChart(List<Transaction> allTransactions)
        {
            var expenses = allTransactions.Where(t => t.Type == "expense").ToList();
            if (!expenses.Any())
            {
                ChartExpenses.Series = new SeriesCollection();
                ChartPrevMonthExpenses.Series = new SeriesCollection();
                LegendComparisonList.ItemsSource = null;
                return;
            }

            var latestDate = expenses.Max(t => t.Date);
            var currentMonthStart = new DateTime(latestDate.Year, latestDate.Month, 1);
            var prevMonthStart = currentMonthStart.AddMonths(-1);

            LblChartTitle.Text = $"Расходы по категориям:";

            var currentExpenses = expenses
                .Where(t => t.Date >= currentMonthStart && t.Date < currentMonthStart.AddMonths(1))
                .GroupBy(t => string.IsNullOrWhiteSpace(t.Category) ? "Разное" : t.Category)
                .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

            var prevExpenses = expenses
                .Where(t => t.Date >= prevMonthStart && t.Date < currentMonthStart)
                .GroupBy(t => string.IsNullOrWhiteSpace(t.Category) ? "Разное" : t.Category)
                .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

            var allCategories = currentExpenses.Keys
                .Union(prevExpenses.Keys)
                .OrderByDescending(c => currentExpenses.GetValueOrDefault(c, 0))
                .ThenByDescending(c => prevExpenses.GetValueOrDefault(c, 0))
                .ToList();

            // 1. Внутренняя яркая диаграмма (текущий месяц)
            var currentSeries = new SeriesCollection();
            foreach (var cat in allCategories)
            {
                var val = currentExpenses.GetValueOrDefault(cat, 0);
                if (val <= 0) continue;

                currentSeries.Add(new PieSeries
                {
                    Title = $"{cat} ({currentMonthStart:MM.yyyy})",
                    Values = new ChartValues<decimal> { val },
                    Fill = GetCategoryBrush(cat),
                    DataLabels = true,
                    LabelPoint = p => $"{p.Y:N0} р. ({p.Participation:P0})"
                });
            }

            // 2. Внешняя фоновая диаграмма (прошлый месяц)
            var prevSeries = new SeriesCollection();
            foreach (var cat in allCategories)
            {
                var val = prevExpenses.GetValueOrDefault(cat, 0);
                if (val <= 0) continue;

                prevSeries.Add(new PieSeries
                {
                    Title = $"{cat} ({prevMonthStart:MM.yyyy})",
                    Values = new ChartValues<decimal> { val },
                    Fill = GetCategoryBrush(cat),
                    DataLabels = true,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5A3A42")),
                    LabelPoint = p => $"{cat}: {p.Y:N0} р."
                });
            }

            ChartExpenses.Series = currentSeries;
            ChartPrevMonthExpenses.Series = prevSeries;

            // 3. Боковая панель сравнения по категориям
            LegendComparisonList.ItemsSource = allCategories.Select(cat => new
            {
                Category = cat,
                Color = GetCategoryBrush(cat),
                CurrentText = $"Текущий : {currentExpenses.GetValueOrDefault(cat, 0):N2} руб.",
                PrevText = $"Прошлый : {prevExpenses.GetValueOrDefault(cat, 0):N2} руб."
            }).ToList();
        }

        // Переключение закладок режимов отображения диаграммы
        private void ChartMode_Changed(object sender, RoutedEventArgs e)
        {
            if (ChartExpenses == null || ChartPrevMonthExpenses == null) return;

            if (RbBothMonths?.IsChecked == true)
            {
                ChartExpenses.Visibility = Visibility.Visible;
                ChartExpenses.Margin = new Thickness(65);
                ChartExpenses.InnerRadius = 35;

                ChartPrevMonthExpenses.Visibility = Visibility.Visible;
                ChartPrevMonthExpenses.Opacity = 0.38;
                ChartPrevMonthExpenses.InnerRadius = 125;
            }
            else if (RbCurrentMonth?.IsChecked == true)
            {
                ChartPrevMonthExpenses.Visibility = Visibility.Collapsed;

                ChartExpenses.Visibility = Visibility.Visible;
                ChartExpenses.Margin = new Thickness(15);
                ChartExpenses.InnerRadius = 45;
            }
            else if (RbPrevMonth?.IsChecked == true)
            {
                ChartExpenses.Visibility = Visibility.Collapsed;

                ChartPrevMonthExpenses.Visibility = Visibility.Visible;
                ChartPrevMonthExpenses.Opacity = 1.0;
                ChartPrevMonthExpenses.InnerRadius = 45;
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtTitle.Text) || !decimal.TryParse(TxtAmount.Text, out decimal amount))
            {
                MessageBox.Show("Заполните название и корректную сумму!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedTypeItem = (ComboBoxItem)CmbType.SelectedItem;
            string type = selectedTypeItem.Tag.ToString()!;

            var selectedDate = DpDate.SelectedDate ?? DateTime.Now;
            var fullDate = selectedDate.Date.Add(DateTime.Now.TimeOfDay);

            var newTransaction = new Transaction
            {
                Title = TxtTitle.Text.Trim(),
                Amount = amount,
                Type = type,
                Category = string.IsNullOrWhiteSpace(CmbCategory.Text) ? "Разное" : CmbCategory.Text.Trim(),
                Note = TxtNote.Text.Trim(),
                Date = fullDate
            };

            _db.Transactions.InsertOne(newTransaction);

            TxtTitle.Clear();
            TxtAmount.Clear();
            CmbCategory.SelectedIndex = 0;
            DpDate.SelectedDate = DateTime.Now;
            TxtNote.Clear();

            LoadData();
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (GridTransactions.SelectedItem is Transaction selectedTransaction)
            {
                var result = MessageBox.Show($"Удалить запись \"{selectedTransaction.Title}\"?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    _db.Transactions.DeleteOne(t => t.Id == selectedTransaction.Id);
                    LoadData();
                }
            }
            else
            {
                MessageBox.Show("Выберите запись для удаления из таблицы!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}