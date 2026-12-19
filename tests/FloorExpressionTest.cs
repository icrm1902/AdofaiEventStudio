using System;

namespace AdofaiEventStudio
{
    internal static class FloorExpressionTest
    {
        private static int _checks;

        private static int Main()
        {
            try
            {
                Check("0.1", 0, 1, 0);
                Check("10+i", 0, 100, 10);
                Check("10+i", 89, 100, 99);
                Check("10+i", 99, 100, 109);
                Check("-0.1", 0, 1, -1);
                Check("floor(3.9 + i)", 2, 10, 5);
                Check("ceil(2.1)+i", 3, 10, 6);
                Check("sqrt(i)+1.9", 4, 10, 3);
                Check("max(0, 2.9 - i * 0.5)", 1, 10, 2);
                Check("inc(1.2, 0.5)", 3, 10, 2);
                Check("10+n", 0, 100, 110);
                Check("10", 7, 100, 10);

                CheckInvalid("1 / 0");
                CheckInvalid("sqrt(-1)");
                CheckInvalid("");
                CheckInvalid("10+");

                Console.WriteLine("FloorExpressionTest: PASS (" + _checks + " checks)");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private static void Check(string expression, int index, int total, int expected)
        {
            int actual = NumericExpression.EvaluateFloor(expression, index, total);
            _checks++;
            if (actual != expected)
                throw new InvalidOperationException(
                    expression + " at i=" + index + ", n=" + total +
                    ": expected " + expected + ", got " + actual);
        }

        private static void CheckInvalid(string expression)
        {
            bool rejected = false;
            try
            {
                NumericExpression.EvaluateFloor(expression, 0, 1);
            }
            catch (ArgumentException)
            {
                rejected = true;
            }
            _checks++;
            if (!rejected)
                throw new InvalidOperationException("Invalid floor expression was accepted: " + expression);
        }
    }
}
