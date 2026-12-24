using System;
using GemTD.UI;
using Util.Maths;

static class UiFmtTest
{
	static int bad;
	static void T(string name, string got, string want) { bool ok = got == want; Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}: {got}{(ok ? "" : " instead of " + want)}"); if (!ok) bad++; }

	static int Main()
	{
		UnityEngine.PlayerPrefs.Kept.Clear();
		T("zero", Fmt.Num(0), "0");
		T("one", Fmt.Num(1), "1");
		T("small fraction rounds down", Fmt.Num(0.7), "0");
		T("hundreds", Fmt.Num(999.9), "999");
		T("exact thousand", Fmt.Num(1000), "1,000");
		T("just under ten thousand", Fmt.Num(9999), "9,999");
		T("ten thousand", Fmt.Num(10000), "10.0K");
		T("a millon less one never reads as a million", Fmt.Num(999999), "999K");
		T("million", Fmt.Num(1000000), "1.00M");
		T("billions", Fmt.Num(1.284e9), "1.28B");
		T("trillions", Fmt.Num(new ddouble(4.56, 13)), "45.6T");
		T("first letters", Fmt.Num(new ddouble(1, 15)), "1.00aa");
		T("next letters", Fmt.Num(new ddouble(2, 18)), "2.00ab");
		T("last two letters", Fmt.Num(new ddouble(1, 15 + 3 * 675)), "1.00zz");
		T("three letters", Fmt.Num(new ddouble(1, 15 + 3 * 676)), "1.00aaa");
		T("far away", Fmt.Num(new ddouble(3.2, 10000)).Substring(0, 2), "32");
		T("negative", Fmt.Num(-25000), "-25.0K");
		T("unnormalised mantissa", Fmt.Num(new ddouble(12840, 5)), "1.28B");
		UiPrefs.Scientific = true;
		T("scientific", Fmt.Num(new ddouble(1.284, 9)), "1.28e9");
		T("scientific keeps small numbers plain", Fmt.Num(1234), "1,234");
		UiPrefs.Scientific = false;
		T("percent", Fmt.Percent(0.115), "11.5%");
		T("seconds", Fmt.Time(TimeSpan.FromSeconds(38)), "38 s");
		T("hours", Fmt.Time(TimeSpan.FromMinutes(552)), "9 h 12 min");
		T("days", Fmt.Time(TimeSpan.FromHours(75)), "3 days");
		T("past is zero", Fmt.Time(TimeSpan.FromHours(-1)), "0 s");
		return bad;
	}
}
