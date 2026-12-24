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
		const float PuffEverySeconds = 0.22f;

		static readonly Dictionary<IEntity, EnemyLook> byEntity = new();

		/// <summary>The look of a live enemy, or null if it hasn't got one.</summary>
		public static EnemyLook Of(IEntity entity)
		{
			if (entity == null) return null;
			if (byEntity.TryGetValue(entity, out EnemyLook look)) return look != null ? look : null;
			// Something can happen to an enemy in the very step it appears, before its look has had a frame to introduce itself.
			Transform body = EntityManager.GetTransform(entity);
			look = body != null ? body.GetComponentInChildren<EnemyLook>() : null;
			look?.Meet();
			return look != null && look.entity == entity ? look : null;
		}

		public static int Count => byEntity.Count;

		IEntity entity;
		int statuses; // One bit per StatusType.
		StatusType? worst;
		float sincePuff;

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

		/// <summary>A status took hold, or has worn off.</summary>
		public void Suffer(StatusType status, bool on)
		{
			if (on) statuses |= 1 << (int)status;
			else statuses &= ~(1 << (int)status);
			StatusType? was = worst;
			worst = null;
			foreach (StatusType each in byImportance)
			{
				if ((statuses & 1 << (int)each) == 0) continue;
				worst = each;
				break;
			}
			if (worst != was) sincePuff = PuffEverySeconds; // The first puff comes at once.
		}

		protected override void LateUpdate()
		{
			// The controller is added after the model, so it isn't there yet when this wakes up.
			if (entity == null) Meet();
			if (worst != null && !Effects.WorldStopped)
			{
				sincePuff += Time.deltaTime;
				if (sincePuff >= PuffEverySeconds)
				{
					sincePuff = 0;
					Effects.Status(worst.Value, this);
				}
			}
			base.LateUpdate();
		}

		void Meet()
		{
			if (entity != null) return;
			MonsterController controller = GetComponentInParent<MonsterController>();
			if (controller == null || controller.monster == null) return;
			entity = controller.monster;
			byEntity[entity] = this;
			EnemyDef def = EnemyFactory.DefOf(entity);
			if (def != null) Effects.Arrived(def, transform.position);
		}

		// If enemies are ever pooled, the next one to use this body is someone else.
		void OnDisable()
		{
			if (entity != null && byEntity.TryGetValue(entity, out EnemyLook look) && look == this) byEntity.Remove(entity);
			entity = null;
			statuses = 0;
			worst = null;
		}
	}
}
