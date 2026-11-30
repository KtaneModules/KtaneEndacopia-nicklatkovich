using wawa.Modules;

public class EndacopiaModule : ModdedModule {
	private bool _activated = false;
	private bool _solved = false;

	protected override void OnActivate() {
		base.OnActivate();
		_activated = true;
	}

	protected void Update() {
		if (_activated && !_solved) {
			Solve();
			_solved = true;
		}
	}
}
