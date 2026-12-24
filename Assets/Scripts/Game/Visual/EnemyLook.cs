using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills.Buffs;
using UnityEngine;

namespace GemTD
{
	/// <summary>An enemy's answer to being hit, and what its statuses look like on it: a tint on the model and a few particles about it.</summary>
	public class EnemyLook : ModelLook
	{
		const float LookEverySeconds = 0.15f, PuffEverySeconds = 0.22f;

		static readonly Dictionary<IEntity, EnemyLook> byEntity = new();

		/// <summary>The look of a live enemy, or null.</summary>
		public static EnemyLook Of(IEntity entity) => entity != null && byEntity.TryGetValue(entity, out EnemyLook look) && look != null ? look : null;
		public static int Count => byEntity.Count;

		IEntity entity;
		StatusType? worst;
		float sinceLook, sincePuff;
		bool introduced;

		public StatusType? Showing => worst;

		// The one that matters most to the player first: an enemy shows one tint, never a muddle of three.
		static readonly StatusType[] byImportance =
		{
			StatusType.Freeze, StatusType.Stun, StatusType.Paralyse, StatusType.Burn, StatusType.Poison,
			StatusType.Curse, StatusType.Charm, StatusType.Confuse, StatusType.Weak, StatusType.Slow, StatusType.Silence, StatusType.Blind,
		};

		protected override Color Tint
		{
			get
			{
				if (worst == null) return new Color(1, 1, 1, 0);
				float pulse = VisualSettings.ReducedMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9);
				return worst.Value switch
				{
					StatusType.Freeze => ElementStyle.Hex(0xA8E6FF, 0.78f),
					StatusType.Burn => ElementStyle.Hex(0xFF7A20, 0.4f + 0.2f * pulse),
					StatusType.Poison => ElementStyle.Hex(0x8CE028, 0.42f + 0.1f * pulse),
					StatusType.Stun or StatusType.Paralyse => ElementStyle.Hex(0xFFE95A, 0.25f + 0.2f * pulse),
					StatusType.Slow => ElementStyle.Hex(0x7FB8FF, 0.4f),
					StatusType.Curse or StatusType.Weak => ElementStyle.Hex(0x9A5AE6, 0.45f),
					StatusType.Charm or StatusType.Confuse => ElementStyle.Hex(0xFF8AC8, 0.4f),
					_ => ElementStyle.Hex(0x9A9A9A, 0.35f),
				};
			}
		}

		/// <summary>It took a hit.</summary>
		public void Flinch(float strength = 1)
		{
			FlashWhite(0.75f);
			// Something frozen solid doesn't give.
			if (worst != StatusType.Freeze) Knock(strength);
		}

		protected override void LateUpdate()
		{
			// The controller is added after the model, so it isn't there yet when this wakes up.
			if (entity == null) Meet();
			if (entity != null)
			{
				sinceLook += Time.unscaledDeltaTime;
				if (sinceLook >= LookEverySeconds)
				{
					sinceLook = 0;
					worst = entity.HasLeftField ? null : Worst();
				}
				if (worst != null && !Effects.WorldStopped)
				{
					sincePuff += Time.deltaTime;
					if (sincePuff >= PuffEverySeconds)
					{
						sincePuff = 0;
						Effects.Status(worst.Value, this);
					}
				}
			}
			base.LateUpdate();
		}

		void Meet()
		{
			MonsterController controller = GetComponentInParent<MonsterController>();
			if (controller == null || controller.monster == null) return;
			entity = controller.monster;
			byEntity[entity] = this;
			if (introduced) return;
			introduced = true;
			EnemyDef def = EnemyFactory.DefOf(entity);
			if (def != null) Effects.Arrived(def, transform.position);
		}

		StatusType? Worst()
		{
			foreach (StatusType status in byImportance) if (entity.ContainStatus(status)) return status;
			return null;
		}

		// If enemies are ever pooled, the next one to use this body is someone else.
		void OnDisable()
		{
			if (entity != null && byEntity.TryGetValue(entity, out EnemyLook look) && look == this) byEntity.Remove(entity);
			entity = null;
			introduced = false;
			worst = null;
		}
	}
}
