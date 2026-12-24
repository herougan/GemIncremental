using System;
using UnityEngine;

/// <summary>The engine's own smoke tests (Assets/Scripts/Editor), run from the command line.</summary>
static class EngineTest
{
	static int Main()
	{
		int failures = 0;
		Debug.Listener = line => { if (line.Contains("FAIL")) failures++; };
		TowerDefence.Editor.EntityEventChainSmokeTest.Run();
		TowerDefence.Editor.MapSmokeTest.Run();
		TowerDefence.Editor.RunLoopSmokeTest.Run();
		Console.WriteLine(failures == 0 ? "PASS engine smoke tests" : $"FAIL {failures} engine smoke tests");
		return failures;
	}
}
