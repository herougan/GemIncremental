namespace GemTD.UI
{
	/// <summary>
	/// Brings up whatever the run is waiting for: the room that was entered, what a fight left behind, the
	/// route. Once for each new situation; what the player closes stays closed, and the big button and the
	/// bar bring it back.
	/// </summary>
	public class ExpeditionFlow
	{
		readonly GameUi ui;
		string shown;

		public ExpeditionFlow(GameUi ui) => this.ui = ui;

		public void Look()
		{
			Expedition run = Game.Expedition;
			if (run == null || ui.Splash.Showing || ui.Cards.Showing || ui.Field.Dragging) return;
			string now = $"{run.Step} {run.Act} {run.Row} {run.RelicOffer.Count > 0} {run.Picks.PendingPicks}";
			if (now == shown) return;
			shown = now;
			Show();
		}

		/// <summary>Also what the big button does while there's no fight.</summary>
		public void Show()
		{
			Expedition run = Game.Expedition;
			if (run.Step == ExpeditionStep.Over) { ui.Close(); ui.Cards.RunOver(); }
			else if (run.HasPick) { ui.Close(); ui.Cards.Rewards(); }
			// The field has to be seen to be prepared. The bar still shows who's coming.
			else if (run.Step == ExpeditionStep.Fight) ui.Close();
			else ui.Open(Trek.Here());
		}
	}
}
