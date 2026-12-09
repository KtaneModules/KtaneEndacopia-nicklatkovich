using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using wawa.Modules;

public class EndacopiaModule : ModdedModule {
	public static readonly Vector2 GRID_SIZE = new Vector2(6, 3);
	public static readonly Vector2 CELLS_OFFSET = new Vector2(17, 21);

	// prefabs
	public CellComponent CellPrefab;

	// self components
	public KMSelectable Selectable;

	// children
	public Transform GridTransform;
	public KMSelectable ResetButton;
	public KMSelectable SubmitButton;

	// properties
	private readonly List<CellComponent> Cells = new List<CellComponent>();

	protected override void OnActivate() {
		base.OnActivate();
		for (int x = 0; x < GRID_SIZE.x; x++) for (int y = 0; y < GRID_SIZE.y; y++) {
			CellComponent cell = Instantiate(CellPrefab);
			cell.gameObject.SetActive(true);
			cell.transform.parent = GridTransform;
			cell.transform.localScale = Vector3.one;
			cell.transform.localRotation = Quaternion.identity;
			Vector2 position = new Vector2(x + .5f, y + .5f) - GRID_SIZE * .5f;
			cell.transform.localPosition = new Vector3(position.x * CELLS_OFFSET.x, 0, position.y * CELLS_OFFSET.y);
			cell.Selectable.Parent = Selectable;
			cell.Selectable.OnInteract += () => { OnCellPressed(cell); return false; };
			Cells.Add(cell);
		}
		Selectable.Children = Selectable.Children.Concat(Cells.Select(c => c.Selectable)).ToArray();
		Selectable.UpdateChildrenProperly();
		OnStageReset();
		ResetButton.OnInteract += () => { OnStageReset(); return false; };
		SubmitButton.OnInteract += () => { OnSubmit(); return false; };
	}

	private void OnCellPressed(CellComponent cell) {
		if (cell.Value < 0) return;
		UpdateCell(cell, (cell.Value + 1) % 6);
	}

	private void UpdateCell(CellComponent cell, int newValue) {
		cell.Value = newValue;
		if (newValue < 0) {
			cell.Active = false;
			cell.Text = "";
		} else {
			cell.Active = true;
			cell.Text = " !$%^*"[newValue].ToString();
		}
	}

	private void OnStageReset() {
		foreach (CellComponent cell in Cells) {
			int value = Random.Range(0, 2) == 0 ? -1 : Random.Range(0, 6);
			UpdateCell(cell, value);
		}
	}

	private void OnSubmit() {
		Solve();
	}
}
