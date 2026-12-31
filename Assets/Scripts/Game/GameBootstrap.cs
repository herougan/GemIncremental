using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TowerDefence.Entity;
using TowerDefence.Manager;
using TowerDefence.Stages;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The one component the scene needs. Makes the managers, fills Game with every system there is, loads
	/// the save, shows the board and sets it going.
	///
	/// The other areas are found by name rather than called directly, so the game boots with whichever of
	/// them are present: a missing one leaves its slot on Game empty, which everything already allows for,
	/// and one that throws is reported and left behind. A build strips code that nothing seems to call;
	/// Assets/link.xml keeps this from being one of those.
	/// </summary>
	public class GameBootstrap : MonoBehaviour
	{
		public static GameBootstrap Instance { get; private set; }

		public Board Board { get; private set; }
		public RunLoop Run { get; private set; }
		public Mulligan Mulligan { get; private set; }
		/// <summary>Set instead of the two above when the scene boots into the rogue-lite. See GameMode.</summary>
		public Expedition Expedition { get; private set; }

		void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
			Boot();
		}

		void OnDestroy()
		{
			if (Instance != this) return;
			Instance = null;
			Run?.Detach();
			Mulligan?.Detach();
			Expedition?.Detach();
			Board?.Detach();
			BoardInput.Clear();
			BoardCamera.Viewport = () => new Rect(0, 0, 1, 1);
		}

		void Boot()
		{
			Application.targetFrameRate = 60;
			// A long hitch is dropped rather than caught up on: at 3x, a third of a second would be 50 steps in one frame.
			Time.maximumDeltaTime = 0.1f;
			// Statics outlive a scene reload, and Play Mode too with domain reload off.
			Game.Reset();
			TickManager.Frozen = false;
			TickManager.Speed = 1;

			Manager<EntityManager>();
			Manager<TickManager>();
			Manager<GameManager>(); // Makes Player, which owns the gold and the forges.

			if (GameMode.Now == Mode.Expedition)
			{
				BootExpedition();
				return;
			}

			Call("GemTD.MetaSystems", "Install");
			Call("GemTD.GemSystems", "Install");
			FillGaps();

			Game.Board = Board = new Board();
			Game.Run = Run = new RunLoop(Board);
			Game.Mulligan = Mulligan = new Mulligan();
			Call(typeof(Player.Player).GetProperty("Forges")?.GetValue(GameManager.Instance.Player), "Install"); // Again, now that there's a save to join.
			// After the inventory: a loaded board lays out the gems it finds there. And after the forges: how many gems
			// and rocks fit, and how tough the Core is, is theirs to say.
			foreach (ISaveable part in new ISaveable[] { Board, Run, Mulligan }) Game.Save?.Register(part);
			Board.Attach();
			(Game.Places as Places)?.Attach(Board);
			(Game.Teams as Teams)?.Attach(Board);
			Run.Attach();
			Manager<EntityWaveManager>(); // After Run has its ear to the ground: see RunLoop.OnReached.
			Mulligan.Attach();

			bool returning = LoadSave();
			if (Game.Inventory != null && Game.Inventory.All.Count == 0 && GemLibrary.TryGet(Balance.StarterGem, out _)) Game.Inventory.Grant(Balance.StarterGem, GrantReason.Starter);

			Run.ShowStage();
			BoardView.Create(Board);
			BoardCamera.Create(Board);
			Component("GemTD.MetaRunner");
			Call("GemTD.AudioDirector", "Boot");
			Call("GemTD.VisualDirector", "Boot");
			bool hasInterface = StartInterface();

			// A new player places a gem and presses Start. Anyone coming back finds it running.
			if (returning || !hasInterface) Run.StartRun();
		}

		/// <summary>The same game on other systems: no forges, quests or idle earnings, and a save of its own.</summary>
		void BootExpedition()
		{
			MetaSystems.Uninstall();
			GameManager.Instance.Player.Forges.Uninstall();

			Wallet wallet = new();
			Inventory inventory = new();
			SaveSystem save = new(System.IO.Path.Combine(Application.persistentDataPath, "expedition"));
			Game.Wallet = wallet;
			Game.Save = save;
			Game.Inventory = inventory;
			Game.Levels = new GemLevels();
			Game.Fusion = new Fusion(inventory);
			Game.Board = Board = new Board();
			Teams teams = new Teams().MeetAll();
			Game.Teams = teams;
			Game.Run = Game.Expedition = Expedition = new Expedition(Board);
			Game.Mulligan = Expedition.Picks;
			GameMode.Save = Expedition.SaveNow;
			save.Listen();
			// The Hall first, since its upgrades say how much fits; the run last, since it may set the others back to before a fight.
			foreach (ISaveable part in new ISaveable[] { Expedition.Hall, Expedition.Words, wallet, inventory, Board, Expedition.Picks, Expedition }) save.Register(part);

			Board.Attach();
			teams.Attach(Board);
			Expedition.Attach();
			Manager<EntityWaveManager>(); // After Expedition, for the same reason as after Run.
			save.Load();

			Expedition.ShowStage();
			BoardView.Create(Board);
			BoardCamera.Create(Board);
			gameObject.AddComponent<ExpeditionRunner>();
			Call("GemTD.AudioDirector", "Boot");
			Call("GemTD.VisualDirector", "Boot");
			StartInterface();
		}

		bool LoadSave()
		{
			if (Game.Save != null) return Game.Save.Load();
			foreach (ISaveable part in new ISaveable[] { Board, Run, Mulligan }) part.Load(null);
			return false;
		}

		bool StartInterface()
		{
			Type type = Find("GemTD.UI.GameUi");
			if (type != null && Call(type.FullName, "Create"))
			{
				MethodInfo viewport = type.GetProperty("FieldViewport")?.GetGetMethod();
				if (viewport != null) BoardCamera.Viewport = (Func<Rect>)Delegate.CreateDelegate(typeof(Func<Rect>), viewport);
				return true;
			}

			// Bare hands: drag a gem to move it, tap the path to lay or lift a rock.
			gameObject.AddComponent<BoardInput>();
			BoardInput.Dropped += (from, to) =>
			{
				GemInstance gem = Board.GemAt(from);
				if (gem != null) Board.Place(gem, to);
			};
			BoardInput.Tapped += tile =>
			{
				if (!Board.RemoveRock(tile)) Board.PlaceRock(tile);
			};
			return false;
		}

		#region Finding the parts

		void Manager<T>() where T : MonoBehaviour
		{
			if (FindAnyObjectByType<T>() == null) gameObject.AddComponent<T>();
		}

		static Type Find(string type) => typeof(GameBootstrap).Assembly.GetType(type);

		/// <summary>False if there's no such class or method, or it failed.</summary>
		static bool Call(string type, string method)
		{
			Type found = Find(type);
			return found != null && Call(found, null, method);
		}

		static void Call(object on, string method)
		{
			if (on != null) Call(on.GetType(), on, method);
		}

		static bool Call(Type type, object on, string method)
		{
			MethodInfo found = type.GetMethod(method, BindingFlags.Public | (on == null ? BindingFlags.Static : BindingFlags.Instance));
			if (found == null) return false;
			return Try($"{type.Name}.{method}", () => found.Invoke(on, found.GetParameters().Select(p => p.DefaultValue).ToArray()));
		}

		void Component(string type)
		{
			Type found = Find(type);
			if (found != null) Try(type, () => gameObject.AddComponent(found));
		}

		static bool Try(string what, Action action)
		{
			try
			{
				action();
				return true;
			}
			catch (Exception e)
			{
				Debug.LogError($"{what} failed, and the game starts without it: {(e as TargetInvocationException)?.InnerException ?? e}");
				return false;
			}
		}

		/// <summary>Any slot on Game still empty gets the one class that fits it, if it asks for nothing that isn't on Game already.</summary>
		static void FillGaps()
		{
			// The board's own three are made in Boot; sound and saving have a lifetime of their own.
			HashSet<Type> notHere = new() { typeof(IBoard), typeof(IRunLoop), typeof(IMulligan), typeof(IAudio), typeof(ISaveSystem) };
			FieldInfo[] slots = typeof(Game).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType.IsInterface).ToArray();
			foreach (FieldInfo slot in slots)
			{
				if (slot.GetValue(null) != null || notHere.Contains(slot.FieldType)) continue;
				// Slots are filled in the order they're declared, so the inventory is there for whatever is made from it.
				object[] here = slots.Select(f => f.GetValue(null)).Where(v => v != null).ToArray();
				foreach (Type type in typeof(GameBootstrap).Assembly.GetTypes())
				{
					if (!type.IsClass || type.IsAbstract || !slot.FieldType.IsAssignableFrom(type) || typeof(MonoBehaviour).IsAssignableFrom(type)) continue;
					ConstructorInfo constructor = type.GetConstructors().FirstOrDefault(c => c.GetParameters().All(p => here.Any(p.ParameterType.IsInstanceOfType)));
					if (constructor == null) continue;
					bool made = Try(type.Name, () =>
					{
						object system = constructor.Invoke(constructor.GetParameters().Select(p => here.First(p.ParameterType.IsInstanceOfType)).ToArray());
						slot.SetValue(null, system);
						if (system is ISaveable part) Game.Save?.Register(part);
					});
					if (made) break;
				}
			}
		}

		#endregion Finding the parts
	}
}
