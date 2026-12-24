namespace TowerDefence.Entity.Tower
{
	/// <summary>What a Tower does with an attack once TowerController has decided it gets one, and at whom.</summary>
	public interface IWeapon
	{
		/// <summary>Every step, attacking or not: for whatever runs on its own clock.</summary>
		void Tick(float dt);
		void Fire(Battlefield.Walker target);
	}
}
