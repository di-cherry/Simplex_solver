using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace simplex_solver
{
    public partial class MainWindow : Window
    {
        private TextBox[,] aBoxes;
        private TextBox[] bBoxes;
        private TextBox[] cBoxes;
        private ComboBox[] signBoxes;

        private int m = 4;
        private int n = 3;

        public MainWindow()
        {
            InitializeComponent();
            CreateMatrixUI(m, n);
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtM.Text, out m) || m <= 0)
            {
                MessageBox.Show("Ошибка: m должно быть > 0");
                return;
            }

            if (!int.TryParse(TxtN.Text, out n) || n <= 0)
            {
                MessageBox.Show("Ошибка: n должно быть > 0");
                return;
            }

            CreateMatrixUI(m, n);
        }

        private void CreateMatrixUI(int m, int n)
        {
            GridMatrix.Children.Clear();
            GridMatrix.RowDefinitions.Clear();
            GridMatrix.ColumnDefinitions.Clear();

            for (int j = 0; j < n + 2; j++)
                GridMatrix.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            // Заголовки
            GridMatrix.RowDefinitions.Add(new RowDefinition());
            for (int j = 0; j < n; j++)
            {
                var label = new TextBlock
                {
                    Text = $"x{j + 1}",
                    FontWeight = FontWeights.Bold,
                    Width = 60,
                    Margin = new Thickness(3)
                };
                Grid.SetRow(label, 0);
                Grid.SetColumn(label, j);
                GridMatrix.Children.Add(label);
            }

            var signLabel = new TextBlock { Text = "Знак", FontWeight = FontWeights.Bold, Width = 60, Margin = new Thickness(3) };
            Grid.SetRow(signLabel, 0);
            Grid.SetColumn(signLabel, n);
            GridMatrix.Children.Add(signLabel);

            var rhsLabel = new TextBlock { Text = "bi", FontWeight = FontWeights.Bold, Width = 60, Margin = new Thickness(3) };
            Grid.SetRow(rhsLabel, 0);
            Grid.SetColumn(rhsLabel, n + 1);
            GridMatrix.Children.Add(rhsLabel);

            aBoxes = new TextBox[m, n];
            bBoxes = new TextBox[m];
            signBoxes = new ComboBox[m];

            for (int i = 0; i < m; i++)
            {
                GridMatrix.RowDefinitions.Add(new RowDefinition());

                for (int j = 0; j < n; j++)
                {
                    var tb = new TextBox { Width = 60, Text = "0", Margin = new Thickness(3) };
                    aBoxes[i, j] = tb;
                    Grid.SetRow(tb, i + 1);
                    Grid.SetColumn(tb, j);
                    GridMatrix.Children.Add(tb);
                }

                var cb = new ComboBox
                {
                    Width = 60,
                    Margin = new Thickness(3),
                    ItemsSource = new string[] { "<=", ">=", "=" },
                    SelectedIndex = 0
                };
                signBoxes[i] = cb;
                Grid.SetRow(cb, i + 1);
                Grid.SetColumn(cb, n);
                GridMatrix.Children.Add(cb);

                var tbB = new TextBox { Width = 60, Text = "0", Margin = new Thickness(3) };
                bBoxes[i] = tbB;
                Grid.SetRow(tbB, i + 1);
                Grid.SetColumn(tbB, n + 1);
                GridMatrix.Children.Add(tbB);
            }

            GridMatrix.RowDefinitions.Add(new RowDefinition());
            var cjLabel = new TextBlock { Text = "Cj:", FontWeight = FontWeights.Bold, Width = 60, Margin = new Thickness(3) };
            Grid.SetRow(cjLabel, m + 1);
            Grid.SetColumn(cjLabel, 0);
            GridMatrix.Children.Add(cjLabel);

            cBoxes = new TextBox[n];
            for (int j = 0; j < n; j++)
            {
                var tb = new TextBox { Width = 60, Text = "0", Margin = new Thickness(3) };
                cBoxes[j] = tb;
                Grid.SetRow(tb, m + 1);
                Grid.SetColumn(tb, j + 1);
                GridMatrix.Children.Add(tb);
            }

            TxtLog.Clear();
            TxtResult.Text = "";
        }

        private bool ReadInputs(out double[,] A, out double[] B, out double[] C, out string[] signs)
        {
            A = new double[m, n];
            B = new double[m];
            C = new double[n];
            signs = new string[m];

            try
            {
                for (int i = 0; i < m; i++)
                {
                    for (int j = 0; j < n; j++)
                        A[i, j] = double.Parse(aBoxes[i, j].Text, CultureInfo.InvariantCulture);

                    B[i] = double.Parse(bBoxes[i].Text, CultureInfo.InvariantCulture);
                    signs[i] = signBoxes[i].SelectedItem.ToString();
                }

                for (int j = 0; j < n; j++)
                    C[j] = double.Parse(cBoxes[j].Text, CultureInfo.InvariantCulture);
            }
            catch
            {
                MessageBox.Show("Ошибка ввода данных!");
                return false;
            }

            return true;
        }
        private void BtnSolve_Click(object sender, RoutedEventArgs e)
        {
            if (!ReadInputs(out double[,] A, out double[] B, out double[] C, out string[] signs))
                return;

            TxtLog.Text = BuildConstraintsString(A, B, signs) + "\n\n";

            NormalizeConstraints(A, B, signs, C, out double[,] An, out double[] Bn, out double[] Cn, out int artificialCount);

            bool maximize = ChkMaximize.IsChecked == true;

            var solver = new SimplexSolver(An, Bn, Cn);

            string log;
            double[] result = solver.Solve(maximize, out log);

            TxtLog.Text += log;

            if (result != null)
            {
                double f = ComputeF(result.Take(C.Length).ToArray(), C, maximize);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(BuildFFormula(C));
                sb.AppendLine();
                for (int j = 0; j < C.Length; j++)
                    sb.AppendLine($"x{j + 1} = {result[j]}");
                sb.AppendLine($"\nF{(maximize ? "max" : "min")} = {f}");
                TxtResult.Text = sb.ToString();
            }
            else
            {
                TxtResult.Text = "Задача не имеет решения (неограничена или несовместна)";
            }
        }


        private void NormalizeConstraints(double[,] A, double[] B, string[] signs,
    double[] C, // <-- добавляем сюда
    out double[,] An, out double[] Bn, out double[] Cn, out int artificialCount)
        {
            artificialCount = signs.Count(s => s == ">=" || s == "=");
            int newN = n + artificialCount;
            An = new double[m, newN];
            Bn = new double[m];
            Cn = new double[newN];

            int artIndex = 0;
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                    An[i, j] = A[i, j];

                Bn[i] = B[i];

                if (signs[i] == ">=")
                {
                    for (int j = 0; j < n; j++)
                        An[i, j] = -An[i, j];
                    Bn[i] = -B[i];
                }

                if (signs[i] == ">=" || signs[i] == "=")
                {
                    An[i, n + artIndex] = 1; // искусственная переменная
                    artIndex++;
                }
            }

            // Целевая функция
            for (int j = 0; j < n; j++)
                Cn[j] = C[j]; // <-- используем переданный C
        }

        private string BuildConstraintsString(double[,] A, double[] B, string[] signs)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Система ограничений:");
            for (int i = 0; i < m; i++)
            {
                StringBuilder row = new StringBuilder();
                for (int j = 0; j < n; j++)
                {
                    if (j > 0 && A[i, j] >= 0)
                        row.Append(" + ");
                    else if (A[i, j] < 0)
                        row.Append(" - ");
                    row.Append($"{Math.Abs(A[i, j])}*x{j + 1}");
                }
                row.Append($" {signs[i]} {B[i]}");
                sb.AppendLine(row.ToString());
            }
            return sb.ToString();
        }
        private void BtnExample_Click(object sender, RoutedEventArgs e)
        {
            TxtM.Text = "4";
            TxtN.Text = "3";
            CreateMatrixUI(4, 3);

            double[,] A =
            {
                {1,0,1},
                {0,4,6},
                {2,3,1},
                {3,1,0}
            };

            double[] B = { 240, 180, 200, 160 };
            double[] C = { 3, 5, 4 };

            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 3; j++)
                    aBoxes[i, j].Text = A[i, j].ToString();

                bBoxes[i].Text = B[i].ToString();
            }

            for (int j = 0; j < 3; j++)
                cBoxes[j].Text = C[j].ToString();

            TxtLog.Text = "Загружен пример (Вариант 15)\n";
        }

        private double ComputeF(double[] x, double[] C, bool maximize)
        {
            double sum = 0;
            for (int j = 0; j < C.Length; j++)
                sum += C[j] * x[j];
            return maximize ? sum : -sum;
        }

        private string BuildFFormula(double[] C)
        {
            StringBuilder sb = new StringBuilder("F = ");
            for (int j = 0; j < C.Length; j++)
            {
                if (j > 0)
                    sb.Append(C[j] >= 0 ? " + " : " - ");
                sb.Append($"{Math.Abs(C[j])}·x{j + 1}");
            }
            return sb.ToString();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            CreateMatrixUI(m, n);
            TxtLog.Clear();
            TxtResult.Text = "";
        }
    }
}
