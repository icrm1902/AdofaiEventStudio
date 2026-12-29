using System;
using System.Collections.Generic;

namespace AdofaiEventStudio
{
    internal static class TrackGeneratorTest
    {
        private static int _checks;

        private static int Main()
        {
            try
            {
                CheckAngle("0", 0, 1, 0f);
                CheckAngle("i*15", 1, 8, 15f);
                CheckAngle("i*15", 7, 8, 105f);
                CheckAngle("n-i", 3, 8, 5f);
                CheckAngle("90*floor(i/2)", 3, 8, 90f);
                CheckAngle("-30", 0, 1, 330f);
                CheckAngle("375", 0, 1, 15f);
                CheckAngle("-360", 0, 1, 0f);
                CheckAngle("360", 0, 1, 360f);
                CheckAngle("-0", 0, 1, 0f);
                CheckInvalid("", 1);
                CheckInvalid("1/0", 1);
                CheckInvalid("sqrt(-1)", 1);
                CheckInvalid("NaN", 1);

                CheckAngles(8, 0f, 15f, 30f, 45f, 60f, 75f, 90f, 105f);
                CheckCountRejected("i", 0);
                CheckCountRejected("i", -1);
                CheckCountRejected("i", TrackGenerator.MaxTilesPerOperation + 1);

                List<float> angles = new List<float> { 0f, 30f, 60f };
                int insertedAt = TrackGenerator.InsertAngles(
                    angles, 1, new[] { 15f, 15f });
                Check(insertedAt == 2, "insert position");
                CheckAnglesOf(angles, 0f, 30f, 15f, 15f, 60f);
                Check(angles[insertedAt] == 15f, "inserted first angle");

                CheckInvalidInsert(angles, -1, new[] { 1f });
                CheckInvalidInsert(angles, angles.Count, new[] { 1f });
                CheckInvalidInsert(angles, 0, new float[0]);

                List<FloorItem> items = new List<FloorItem>
                {
                    new FloorItem(0), new FloorItem(1), new FloorItem(2),
                    new FloorItem(3), new FloorItem(3), new FloorItem(5)
                };
                int changed = TrackGenerator.ShiftFloorsAfter(
                    items, 1, 2, x => x.Floor, (x, floor) => x.Floor = floor);
                Check(changed == 4, "shifted count");
                Check(items[0].Floor == 0 && items[1].Floor == 1 &&
                    items[2].Floor == 4 && items[3].Floor == 5 &&
                    items[4].Floor == 5 && items[5].Floor == 7, "shifted floors");

                Console.WriteLine("TrackGeneratorTest: PASS (" + _checks + " checks)");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private sealed class FloorItem
        {
            public int Floor;
            public FloorItem(int floor) { Floor = floor; }
        }

        private static void CheckAngle(string expression, int index, int count, float expected)
        {
            float actual = TrackGenerator.EvaluateAngle(expression, index, count);
            Check(actual == expected, expression + " at i=" + index + " expected " + expected + " got " + actual);
            Check(!float.IsNegativeInfinity(actual) && !float.IsNaN(actual), "finite angle");
        }

        private static void CheckAngles(int count, params float[] expected)
        {
            float[] actual = TrackGenerator.BuildAngles("i*15", count);
            Check(actual.Length == expected.Length, "generated count");
            for (int i = 0; i < expected.Length; i++)
                Check(actual[i] == expected[i], "generated angle at " + i);
        }

        private static void CheckAnglesOf(List<float> actual, params float[] expected)
        {
            Check(actual.Count == expected.Length, "angle list count");
            for (int i = 0; i < expected.Length; i++)
                Check(actual[i] == expected[i], "angle list item at " + i);
        }

        private static void CheckCountRejected(string expression, int count)
        {
            bool rejected = false;
            try { TrackGenerator.BuildAngles(expression, count); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "count should be rejected: " + count);
        }

        private static void CheckInvalid(string expression, int count)
        {
            bool rejected = false;
            try { TrackGenerator.BuildAngles(expression, count); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "invalid angle expression accepted: " + expression);
        }

        private static void CheckInvalidInsert(List<float> angles, int after, float[] inserted)
        {
            bool rejected = false;
            try { TrackGenerator.InsertAngles(angles, after, inserted); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "invalid insertion accepted: " + after);
        }

        private static void Check(bool condition, string message)
        {
            _checks++;
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
