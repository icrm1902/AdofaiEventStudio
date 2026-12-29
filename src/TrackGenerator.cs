using System;
using System.Collections.Generic;
using System.Globalization;

namespace AdofaiEventStudio
{
    /// <summary>
    /// Pure helpers for inserting angle-form tiles into the current chart.
    /// They deliberately have no Unity or game assembly dependency so the
    /// angle evaluation and floor migration can be covered by unit tests.
    /// </summary>
    internal static class TrackGenerator
    {
        internal const int MaxTilesPerOperation = 10000;

        internal static float EvaluateAngle(string expression, int index, int count)
        {
            if (string.IsNullOrWhiteSpace(expression))
                throw new ArgumentException("轨道角度表达式不能为空。");

            double value = NumericExpression.Evaluate(expression, index, count, 0);
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException(
                    "轨道角度表达式在第 " + (index + 1) + " 节的结果不是有限数字。");
            if (Math.Abs(value) > 1000000000d)
                throw new ArgumentException(
                    "轨道角度表达式的结果过大（第 " + (index + 1) + " 节）。");

            // The editor stores tile headings in degrees. Negative or >360
            // results are wrapped; an explicit 360 is kept because it is a
            // meaningful direction on its own.
            if (value < 0 || value > 360)
            {
                value %= 360d;
                if (value < 0)
                    value += 360d;
            }
            float angle = (float)value;
            if (angle == 0f)
                angle = 0f; // normalise negative zero
            return angle;
        }

        internal static float[] BuildAngles(string expression, int count)
        {
            if (count < 1)
                throw new ArgumentException("生成数量必须大于 0。");
            if (count > MaxTilesPerOperation)
                throw new ArgumentException(
                    "单次最多生成 " + MaxTilesPerOperation + " 节轨道。");

            float[] angles = new float[count];
            for (int i = 0; i < count; i++)
                angles[i] = EvaluateAngle(expression, i, count);
            return angles;
        }

        /// <summary>
        /// Inserts tiles immediately AFTER <paramref name="afterFloor"/>.
        /// Floor 0 is the starting tile, so newAngles[0] becomes floor
        /// afterFloor + 1 and every old tile after it moves to the right.
        /// </summary>
        internal static int InsertAngles(List<float> angleData, int afterFloor, float[] newAngles)
        {
            if (angleData == null)
                throw new ArgumentNullException("angleData");
            if (newAngles == null || newAngles.Length == 0)
                throw new ArgumentException("没有要插入的轨道。");
            if (angleData.Count == 0)
                throw new InvalidOperationException("当前关卡没有可用的轨道数据。");
            if (afterFloor < 0 || afterFloor >= angleData.Count)
                throw new ArgumentOutOfRangeException(
                    "afterFloor",
                    "插入位置必须在 0 到 " + (angleData.Count - 1) +
                    " 之间（楼层 0 是起始方块，填写在其后插入）。");

            int insertAt = afterFloor + 1;
            angleData.InsertRange(insertAt, newAngles);
            return insertAt;
        }

        /// <summary>
        /// Mirrors the editor's floor migration when tiles are inserted after
        /// a floor: only events STRICTLY after the anchor move. Events on the
        /// anchor stay attached to it, while the newly inserted tiles start at
        /// anchor + 1.
        /// </summary>
        internal static int ShiftFloorsAfter<T>(
            IEnumerable<T> items,
            int afterFloor,
            int offset,
            Func<T, int> getFloor,
            Action<T, int> setFloor)
        {
            if (items == null || offset == 0)
                return 0;
            int shifted = 0;
            foreach (T item in items)
            {
                int floor = getFloor(item);
                if (floor > afterFloor)
                {
                    setFloor(item, floor + offset);
                    shifted++;
                }
            }
            return shifted;
        }

        internal static string FormatAngle(float angle)
        {
            return angle.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
