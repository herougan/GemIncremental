using System;
using GemTD;

static class FoundationTest
{
	static int bad;
	static void T(string name, bool ok) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}"); if (!ok) bad++; }

	static int Main()
	{
		T("round 0 is the baseline", Math.Abs((double)Balance.HealthScale(0) - 1) < 1e-9);
		double late = (double)(Balance.HealthScale(1010) / Balance.HealthScale(1000));
		T("late health doubles every 10 rounds", Math.Abs(late - 2) < 0.01);
		double attack = (double)(Balance.AttackScale(1010) / Balance.AttackScale(1000));
		T("late attack grows 1.1x every 10 rounds", Math.Abs(attack - 1.1) < 0.01);
		T("early growth is polynomial-led", (double)Balance.HealthScale(20) > 2 * (double)Balance.Doublings(20));
		return bad;
	}
}
