using System;

namespace AdofaiEventStudio
{
    internal static class TextTemplateTest
    {
        private static int _checks;

        private static int Main()
        {
            try
            {
                // Existing numeric placeholders and replacement order.
                Check(@"a[1]", 0, 10, 1, @"a1");
                Check(@"a[1]", 2, 10, 1, @"a3");
                Check(@"s[1]a[2]", 0, 10, 2, @"s1a2");
                Check(@"s[1]a[2]", 1, 10, 2, @"s2a3");
                Check(@"v[i*2]", 3, 10, 1, @"v6");
                Check(@"x[1.5]", 0, 10, 1, @"x1.5");
                Check(@"a[1]b[2]", 0, 10, 1, @"a1b[2]");
                Check(@"  a[1]  ", 0, 10, 1, @"a1");
                Check(@"a[]b[1]", 5, 10, 1, @"a[]b[1]");
                Check(@"a[1", 5, 10, 1, @"a[1");
                Check(@" a[1] ", 5, 10, 0, @" a[1] ");

                // The reported filename: lock [asdf] literally, keep [1] active.
                Check(@"asdf\[asdf\]asdf[1].png", 0, 10, 1, @"asdf[asdf]asdf1.png");
                Check(@"asdf\[asdf\]asdf[1].png", 2, 10, 1, @"asdf[asdf]asdf3.png");

                // Escaping both bracket pairs makes the entire filename literal.
                Check(
                    @"asdf\[asdf\]asdf\[1\].png",
                    2,
                    10,
                    1,
                    @"asdf[asdf]asdf[1].png");
                Check(@"a\[1\]b", 5, 10, 1, @"a[1]b");
                Check(@"\[\]", 0, 10, 1, @"[]");

                // Escaped brackets never consume the read-count budget.
                Check(@"\[x\]s[1]a[2]", 0, 10, 2, @"[x]s1a2");
                Check(@"s\[1\]a[2]", 1, 10, 1, @"s[1]a3");

                // Literal backslashes and unknown escape sequences.
                Check(@"a\\b", 0, 10, 1, @"a\b");
                Check(@"a\", 0, 10, 1, @"a\");
                Check(@"a\\\[1\]", 0, 10, 1, @"a\[1]");
                Check(@"a\\[1]", 0, 10, 1, @"a\1");
                Check(@"C:\temp\new", 0, 10, 1, @"C:\temp\new");
                Check(@"\x[1]", 0, 10, 1, @"\x1");
                Check(@"a\ b", 0, 10, 1, @"a\ b");

                // Escapes are still decoded after the read-count is exhausted
                // or placeholder scanning has stopped.
                Check(@"a[1]b\[2\]", 0, 10, 1, @"a1b[2]");
                Check(@"a[1]c\\d", 0, 10, 1, @"a1c\d");
                Check(@"a[]b\[1\]", 0, 10, 1, @"a[]b[1]");
                Check(@"[1\]", 0, 10, 1, @"[1]");

                Console.WriteLine("TextTemplateTest: PASS (" + _checks + " checks)");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private static void Check(
            string text,
            int index,
            int total,
            int readCount,
            string expected)
        {
            string actual = TextTemplate.Expand(text, index, total, readCount);
            _checks++;
            if (actual != expected)
                throw new InvalidOperationException(
                    "input [" + text + "] at i=" + index + ", n=" + total +
                    ", read=" + readCount + ": expected [" + expected +
                    "], got [" + actual + "]");
        }
    }
}
