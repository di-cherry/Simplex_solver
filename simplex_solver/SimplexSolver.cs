using System;
using System.Text;

namespace simplex_solver
{
    public class SimplexSolver
    {
        private double[,] A;
        private double[] B;
        private double[] C;
        private int m, n;
        private int[] basis;

        public SimplexSolver(double[,] A, double[] B, double[] C)
        {
            this.A = A;
            this.B = B;
            this.C = C;

            m = B.Length;
            n = C.Length;

            basis = new int[m];
        }

        public double[] Solve(bool maximize, out string log)
        {
            StringBuilder sb = new StringBuilder();

            // Приведение к стандартной форме
            NormalizeConstraints(out double[,] An, out double[] Bn, out double[] Cn, maximize);

            // Инициализация базиса
            for (int i = 0; i < m; i++)
                basis[i] = n + i;

            // Формируем начальную таблицу Simplex
            double[,] table = new double[m + 1, n + m + 1];
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                    table[i, j] = An[i, j];

                table[i, n + i] = 1; // искусственная переменная
                table[i, n + m] = Bn[i]; // RHS
            }

            for (int j = 0; j < n; j++)
                table[m, j] = maximize ? Cn[j] : -Cn[j];

            sb.AppendLine("Начальная таблица:");
            sb.Append(PrintTable(table));

            double[] solution = Simplex(table, sb);

            log = sb.ToString();
            return solution;
        }

        private void NormalizeConstraints(out double[,] An, out double[] Bn, out double[] Cn, bool maximize)
        {
            int totalCols = n + m;
            An = new double[m, totalCols];
            Bn = new double[m];
            Cn = new double[n];

            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                    An[i, j] = A[i, j];

                An[i, n + i] = 1; // искусственная переменная
                Bn[i] = B[i];
            }

            for (int j = 0; j < n; j++)
                Cn[j] = C[j];
        }

        private double[] Simplex(double[,] table, StringBuilder sb)
        {
            int rows = m;
            int cols = table.GetLength(1) - 1; // последняя колонка RHS

            while (true)
            {
                // Выбор ведущего столбца
                int pivotCol = -1;
                double best = 1e-12;
                for (int j = 0; j < cols; j++)
                {
                    if (table[rows, j] > best)
                    {
                        best = table[rows, j];
                        pivotCol = j;
                    }
                }

                if (pivotCol == -1)
                {
                    sb.AppendLine("Оптимум достигнут.");
                    return ExtractSolution(table);
                }

                // Выбор ведущей строки
                int pivotRow = -1;
                double minRatio = double.PositiveInfinity;
                for (int i = 0; i < rows; i++)
                {
                    if (table[i, pivotCol] > 1e-12)
                    {
                        double ratio = table[i, cols] / table[i, pivotCol];
                        if (ratio < minRatio)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                if (pivotRow == -1)
                {
                    sb.AppendLine("Задача неограничена.");
                    return null;
                }

                sb.AppendLine($"Ведущий столбец: x{pivotCol + 1}");
                sb.AppendLine($"Ведущий элемент: {table[pivotRow, pivotCol]}");
                sb.AppendLine("\nТаблица перед преобразованием:");
                sb.Append(PrintTable(table, pivotRow, pivotCol));

                basis[pivotRow] = pivotCol;

                // Нормализуем ведущую строку
                double pivot = table[pivotRow, pivotCol];
                for (int j = 0; j <= cols; j++)
                    table[pivotRow, j] /= pivot;

                // Обнуляем остальные строки
                for (int i = 0; i <= rows; i++)
                {
                    if (i == pivotRow) continue;
                    double factor = table[i, pivotCol];
                    for (int j = 0; j <= cols; j++)
                        table[i, j] -= factor * table[pivotRow, j];
                }

                sb.AppendLine("Таблица после преобразования:");
                sb.Append(PrintTable(table));
                sb.AppendLine("\n---------------------------------------------\n");
            }
        }

        private string PrintTable(double[,] T, int pivotRow = -1, int pivotCol = -1)
        {
            StringBuilder sb = new StringBuilder();
            int rows = T.GetLength(0);
            int cols = T.GetLength(1);

            sb.AppendLine("-----------------------------------------");

            for (int i = 0; i < rows; i++)
            {
                sb.Append("| ");
                for (int j = 0; j < cols; j++)
                {
                    string cell = T[i, j].ToString("0.##");

                    if (i == pivotRow && j == pivotCol)
                        cell = "[" + cell + "]";

                    sb.Append($"{cell,10} ");
                }
                if (i < basis.Length)
                    sb.AppendLine($"(x{basis[i] + 1})");
                else
                    sb.AppendLine();
            }

            sb.AppendLine("-----------------------------------------\n");
            return sb.ToString();
        }

        private double[] ExtractSolution(double[,] table)
        {
            double[] res = new double[n];
            int rhs = table.GetLength(1) - 1;

            for (int i = 0; i < m; i++)
            {
                if (basis[i] < n)
                    res[basis[i]] = table[i, rhs];
            }

            return res;
        }
    }
}
