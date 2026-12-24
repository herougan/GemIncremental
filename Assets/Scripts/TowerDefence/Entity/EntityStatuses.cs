using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Stats;
using Util.Maths;

namespace TowerDefence.Entity
{
	public partial class Entity
	{
		StatusBlock statuses;

		/// <summary>See StatusBlock for what each type's value means and how they stack.</summary>
		public bool ApplyStatus(StatusType type, ddouble value, float seconds, IEntity source = null, ElementType element = ElementType.None) =>
			(statuses ??= new StatusBlock(this)).Apply(type, value, seconds, source, element);

		public bool ContainStatus(StatusType statusType) => statuses != null && statuses.Has(statusType);
		public double StatusStrength(StatusType statusType) => statuses?.Strength(statusType) ?? 0;
		public bool HasStatusFrom(IEntity source) => statuses != null && statuses.HasFrom(source);
		public void CleanseStatus(StatusType statusType) => statuses?.Cleanse(statusType);

		IStatMod bounty;

		/// <summary>Makes this Entity worth `share` more when it's killed. Only the best offer counts, so several gold gems on one Monster don't add up.</summary>
		public void RaiseBounty(double share)
		{
			if (bounty != null)
			{
				if (bounty.Value >= share) return;
				DeregisterStatMod(bounty);
			}
			bounty = new StatMod(share, StatType.Reward, MathOperation.Percent);
			RegisterStatMod(bounty);
		}
	}
}
