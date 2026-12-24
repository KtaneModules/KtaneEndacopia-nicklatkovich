using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using wawa.Modules;

using Random = UnityEngine.Random;

public class EndacopiaModule : ModdedModule {
	// each stage has unique rule type, so add new types when increasing STAGES or allow duplicates
	public const int STAGES = 4;
	public const int VALUES = 5;
	public const float FULL_RESET_TIME = 2f; // 2 seconds
	public const string VALUE_CHARS = " !^%$*";

	public const string AUDIO_STAGE_RESET = "EndacopiaStageReset";
	public const string AUDIO_FULL_RESET = "EndacopiaFullReset";
	public const string AUDIO_CORRECT = "EndacopiaCorrect";
	public static readonly ReadOnlyCollection<string> AUDIO_CLICKS = Array.AsReadOnly(new string[] {
		"EndacopiaClick0",
		"EndacopiaClick1",
		"EndacopiaClick2",
		"EndacopiaClick3",
	});

	public static readonly Vector2Int GRID_SIZE = new Vector2Int(6, 3);
	public static readonly Vector2 CELLS_OFFSET = new Vector2(17, 21);

	public readonly string TwitchHelpMessage = new[] {
		"\"!{0} reset\" - press reset button.",
		"\"!{0} full reset\" - hold reset button for 2 seconds.",
		"\"!{0} submit\" - press submit button.",
		"\"!{0} A1$\" - set A1 cell to symbol `$`. A-F - columns (left-to-right), 1-3 - rows (top-to-bottom). Symbols: `!^%$*_` (`_` clears the cell). " +
			"Command is chainable. You can use \"reset \" before or/and \" submit\" after this command. Example: \"!{0} reset B2^ C3% submit\".",
		"All commands are case-insensitive.",
	}.Join(" | ");

	// prefabs
	public CellComponent CellPrefab;

	// self components
	public KMSelectable Selectable;
	public KMAudio Audio;

	// children
	public Transform GridTransform;
	public ButtonComponent ResetButton;
	public ButtonComponent SubmitButton;
	public RuleDisplayComponent RuleDisplay;
	public StageDisplayComponent StageDisplay;

	// properties
	private readonly CellComponent[][] Cells = Enumerable.Range(0, GRID_SIZE.x).Select(_ => new CellComponent[GRID_SIZE.y]).ToArray();
	private bool Solved = false;
	private int StageIndex = 0;
	private float ResetButtonHeldAt = -1;
	private int[][] Rules = null;
	private int[][] Grid;

	protected void Start() {
		RuleDisplay.UpdateString("ENDACOPIA");
		for (int x = 0; x < GRID_SIZE.x; x++) for (int y = 0; y < GRID_SIZE.y; y++) {
			int index = x * GRID_SIZE.y + y;
			CellComponent cell = Instantiate(CellPrefab);
			cell.gameObject.SetActive(true);
			cell.transform.parent = GridTransform;
			cell.transform.localScale = Vector3.one;
			cell.transform.localRotation = Quaternion.identity;
			Vector2 position = new Vector2(x + .5f, y + .5f) - new Vector2(GRID_SIZE.x, GRID_SIZE.y) * .5f;
			cell.transform.localPosition = new Vector3(position.x * CELLS_OFFSET.x, 0, position.y * CELLS_OFFSET.y);
			cell.Selectable.Parent = Selectable;
			cell.Selectable.OnInteract += () => { OnCellPressed(cell, index); return false; };
			cell.Selectable.OnInteractEnded += () => { cell.FinishNoise(); };
			cell.Active = false;
			Cells[x][y] = cell;
		}
		Selectable.Children = Selectable.Children.Concat(Cells.SelectMany(row => row.Select(c => c.Selectable))).ToArray();
		Selectable.UpdateChildrenProperly();
	}

	protected void Update() {
		if (ResetButtonHeldAt >= 0) {
			float heldTime = Time.time - ResetButtonHeldAt;
			float resetProgress = heldTime / FULL_RESET_TIME;
			if (resetProgress >= 1) {
				OnResetButtonReleased();
				Audio.PlaySoundAtTransform(AUDIO_FULL_RESET, ResetButton.transform);
				StageIndex = 0;
				Log("Full Reset");
				GenerateRules();
				UpdateDisplay();
				GenerateGrid();
			} else {
				int rotations = Mathf.FloorToInt(resetProgress * 4f);
				ResetButton.transform.localRotation = Quaternion.Euler(0, -rotations * 90f, 0);
			}
		}
	}

	protected IEnumerator ProcessTwitchCommand(string command) {
		if (Solved) yield break;
		command = command.Trim().ToLower();
		if (command == "reset") {
			yield return null;
			yield return new[] { ResetButton.Selectable };
			yield break;
		}
		if (Regex.IsMatch(command, @"^full +reset$")) {
			yield return null;
			yield return ResetButton.Selectable;
			yield return new WaitForSeconds(2f);
			yield return ResetButton.Selectable;
			yield break;
		}
		if (command == "submit") {
			yield return null;
			yield return new[] { SubmitButton.Selectable };
			yield break;
		}
		Debug.Log(command);
		Match match = Regex.Match(command, @"^(?<reset>reset +)?(?<actions>(?:[a-f][1-3] *[_!^%$*] +)*[a-f][1-3] *[_!^%$*])(?<submit> +submit)?$");
		Debug.Log(match.Success);
		if (match.Success) {
			bool reset = match.Groups["reset"].Success;
			bool submit = match.Groups["submit"].Success;
			KeyValuePair<string, char>[] actions = Regex.Matches(match.Groups["actions"].Value, @"([a-f][1-3]) *([_!^%$*])").Cast<Match>()
				.Select(m => new KeyValuePair<string, char>(m.Groups[1].Value, m.Groups[2].Value[0])).ToArray();
			if (actions.Select(a => a.Key).Distinct().Count() != actions.Length) {
				yield return "sendtochaterror {0}, !{1}: command contains duplicate coordinates";
				yield break;
			}
			CellComponent[] actionCells = actions.Select(p => Cells[p.Key[0] - 'a'][GRID_SIZE.y - (p.Key[1] - '0')]).ToArray();
			List<KMSelectable> presses = new List<KMSelectable>();
			if (reset) presses.Add(ResetButton.Selectable);
			for (int i = 0; i < actions.Length; i++) {
				CellComponent cell = actionCells[i];
				if (!cell.Active) {
					yield return "sendtochaterror {0}, !{1}: cell " + actions[i].Key.ToUpper() + " is inactive";
					yield break;
				}
				int reqValue = VALUE_CHARS.IndexOf(actions[i].Value == '_' ? ' ' : actions[i].Value);
				if (reqValue < 0) throw new Exception(string.Format("Unknown symbol `{0}`", actions[i].Value));
				int pressesCount = (reqValue + VALUE_CHARS.Length - cell.Value) % VALUE_CHARS.Length;
				presses.AddRange(Enumerable.Repeat(cell.Selectable, pressesCount));
			}
			if (submit) presses.Add(SubmitButton.Selectable);
			yield return null;
			yield return presses.ToArray();
			yield break;
		}
	}

	protected override void OnActivate() {
		base.OnActivate();
		GenerateRules();
		UpdateDisplay();
		GenerateGrid();
		ResetButton.Selectable.OnInteract += () => { OnResetButtonPressed(); return false; };
		ResetButton.Selectable.OnInteractEnded += () => OnResetButtonReleased();
		SubmitButton.Selectable.OnInteract += () => { OnSubmit(); return false; };
	}

	private void OnCellPressed(CellComponent cell, int index) {
		if (Rules == null || Solved) return;
		if (cell.Value < 0) return;
		Audio.PlaySoundAtTransform(AUDIO_CLICKS[index % 4], cell.transform);
		UpdateCell(cell, (cell.Value + 1) % 6, true);
	}

	private void OnResetButtonPressed() {
		if (Rules == null || Solved) return;
		Audio.PlaySoundAtTransform(AUDIO_STAGE_RESET, ResetButton.transform);
		ResetButtonHeldAt = Time.time;
		ResetStage();
	}

	private void OnResetButtonReleased() {
		ResetButton.transform.localRotation = Quaternion.identity;
		ResetButtonHeldAt = -1;
	}

	private void OnSubmit() {
		if (Rules == null || Solved) return;
		List<string> submittedGrid = new List<string>();
		for (int y = GRID_SIZE.y - 1; y >= 0; y--) {
			submittedGrid.Add(Enumerable.Range(0, GRID_SIZE.x).Select(x => Cells[x][y].Value).Select(v => v < 0 ? '.' : v == 0 ? '_' : VALUE_CHARS[v]).Join(""));
		}
		Log("Submitted: {0}", submittedGrid.Join(" "));
		int[][] validationGrid = Enumerable.Range(0, GRID_SIZE.x).Select(x => Enumerable.Range(0, GRID_SIZE.y).Select(y => Grid[x][y] < 0 ? -1 : 0).ToArray()).ToArray();
		for (int stage = 0; stage <= StageIndex; stage++) {
			switch (Rules[stage][0]) {
				case 0: ApplyTransformation(Rules[stage][1], Rules[stage][2], validationGrid, Grid); break;
				case 1:
					ApplyTransformation(Rules[stage][1], Rules[stage][2], validationGrid, Grid, swap: true);
					ApplyTransformation(Rules[stage][3], Rules[stage][4], validationGrid, Grid);
					break;
				case 2:
					int count = Cells.SelectMany(row => row).Count(c => c.Value == Rules[stage][1]);
					if (count != Rules[stage][2]) {
						Log("Strike! Expected to have {0} `{1}`, but {2} was submitted", Rules[stage][2], VALUE_CHARS[Rules[stage][1]], count);
						Strike();
						return;
					}
					break;
				case 3:
					int countA = Cells.SelectMany(row => row).Count(c => c.Value == Rules[stage][1]);
					int countB = Cells.SelectMany(row => row).Count(c => c.Value == Rules[stage][2]);
					int countC = Cells.SelectMany(row => row).Count(c => c.Value == Rules[stage][3]);
					if (countA + countB != countC) {
						object[] args = Rules[stage].Skip(1).Select(v => VALUE_CHARS[v] as object).ToArray();
						Log("Strike! Expected: #{0}+#{1}=#{2}. Submitted: {3}+{4}={5}", args.Concat(new object[] { countA, countB, countC }).ToArray());
						Strike();
						return;
					}
					break;
				default: throw new NotImplementedException();
			}
		}
		for (int x = 0; x < GRID_SIZE.x; x++) for (int y = 0; y < GRID_SIZE.y; y++) {
			if (validationGrid[x][y] != 0 && validationGrid[x][y] != Cells[x][y].Value) {
				Log("Strike! Expected {0} to be `{1}`, but `{2}` was submitted", CoordToString(x, y), VALUE_CHARS[validationGrid[x][y]], VALUE_CHARS[Cells[x][y].Value]);
				Strike();
				return;
			}
		}
		Log("Stage Solved");
		StageIndex += 1;
		if (StageIndex == 4) {
			Log("Module Solved");
			Solve();
			Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.CorrectChime, transform);
			Solved = true;
			RuleDisplay.UpdateString("SOLVED");
			StageDisplay.SetCompletedStagesCount(4);
		} else {
			Audio.PlaySoundAtTransform(AUDIO_CORRECT, SubmitButton.transform);
			UpdateDisplay();
			GenerateGrid();
		}
	}

	private void ResetStage() {
		for (int x = 0; x < GRID_SIZE.x; x++) for (int y = 0; y < GRID_SIZE.y; y++) UpdateCell(Cells[x][y], Grid[x][y]);
	}

	private void GenerateGrid() {
		List<int> ignoredValuesList = new List<int>();
		for (int stage = 0; stage <= StageIndex; stage++) {
			switch (Rules[stage][0]) {
				case 0: ignoredValuesList.Add(Rules[stage][1]); break;
				case 1: ignoredValuesList.AddRange(Rules[stage].Skip(1).Take(3)); break;
			}
		}
		int[] ignoredValues = ignoredValuesList.ToArray();
		int minCells = 0;
		Grid = null;
		int cellsCount = 0;
		for (int it = 400; it >= 0; it--) {
			if (it == 0) throw new Exception("GRID_GEN_FAILED: iterations overflow");
			if (Grid == null) {
				Grid = Enumerable.Range(0, GRID_SIZE.x).Select(x => new int[GRID_SIZE.y]).ToArray();
				for (int x = 0; x < GRID_SIZE.x; x++) for (int y = 0; y < GRID_SIZE.y; y++) {
					int value = Random.Range(0, StageIndex + 2) == 0 ? -1 : RandValue(includeEmpty: true);
					Grid[x][y] = value;
				}
				cellsCount = Grid.Sum(row => row.Count(v => v >= 0));
				int cellsToAdd = minCells - cellsCount;
				if (cellsToAdd > 0) {
					List<Vector2Int> blocksPositions = new List<Vector2Int>();
					for (int x = 0; x < GRID_SIZE.x; x++) for (int y = 0; y < GRID_SIZE.y; y++) if (Grid[x][y] < 0) blocksPositions.Add(new Vector2Int(x, y));
					if (blocksPositions.Count < cellsToAdd) throw new Exception("GRID_GEN_FAILED: minCells gt total cells");
					foreach (Vector2Int pos in blocksPositions.Shuffle().Take(cellsToAdd).ToArray()) Grid[pos.x][pos.y] = RandValue();
					cellsCount += cellsToAdd;
				}
			}
			List<Vector2Int> transformedPositions;
			if (IsSolvable(Grid, out transformedPositions)) {
				LogLower("Generated in {0} iterations", 400 - it + 1);
				break;
			}
			if (transformedPositions.Count > 0) {
				Vector2Int rnd = transformedPositions.PickRandom();
				Grid[rnd.x][rnd.y] = RandValue(ignoredValues, true);
			} else {
				minCells = cellsCount + 1;
				Grid = null;
			}
		}
		List<string> generatedGrid = new List<string>();
		for (int y = GRID_SIZE.y - 1; y >= 0; y--) {
			generatedGrid.Add(Enumerable.Range(0, GRID_SIZE.x).Select(x => Grid[x][y]).Select(v => v < 0 ? '.' : v == 0 ? '_' : VALUE_CHARS[v]).Join(""));
		}
		Log("Stage #{0} grid: {1}", StageIndex + 1, generatedGrid.Join(" "));
		ResetStage();
	}

	private void UpdateCell(CellComponent cell, int newValue, bool startNoise = false) {
		cell.Active = newValue >= 0;
		cell.UpdateValue(newValue, startNoise);
	}

	private void UpdateDisplay() {
		string currentRule;
		switch (Rules[StageIndex][0]) {
			case 0: currentRule = string.Format("{0}>{1}", VALUE_CHARS[Rules[StageIndex][1]], VALUE_CHARS[Rules[StageIndex][2]]); break;
			case 1: currentRule = string.Format("{0}~{1}|{2}>{3}", Rules[StageIndex].Skip(1).Select(v => VALUE_CHARS[v] as object).ToArray()); break;
			case 2: currentRule = string.Format("{0}{1}", VALUE_CHARS[Rules[StageIndex][1]], Rules[StageIndex][2]); break;
			case 3: currentRule = string.Format("#{0}+#{1}>#{2}", Rules[StageIndex].Skip(1).Select(v => VALUE_CHARS[v] as object).ToArray()); break;
			default: throw new NotImplementedException();
		}
		Log("Stage #{0} rule: {1}", StageIndex + 1, currentRule);
		RuleDisplay.UpdateString(currentRule);
		StageDisplay.SetCompletedStagesCount(StageIndex);
	}

	private void GenerateRules() {
		Rules = new int[STAGES][];
		int[] simpleTransformation;
		{
			int a = RandValue();
			int b = RandValue(ignore: a);
			simpleTransformation = new int[] { 0, a, b };
		}
		int[] doubleTransformation;
		{
			int ignore = simpleTransformation[1];
			int a = RandValue(ignore);
			int b = RandValue(ignore: new int[] { ignore, a });
			int c = RandValue(ignore);
			int d = RandValue(ignore: new int[] { ignore, c });
			doubleTransformation = new int[] { 1, a, b, c, d };
		}
		int[] countReq = new int[] { 2, RandValue(ignore: new int[] { simpleTransformation[1], doubleTransformation[3] }), Random.Range(1, 7) };
		int[] equation;
		{
			int[] ignores = new int[] { simpleTransformation[1], doubleTransformation[3] };
			int a = RandValue(ignores);
			int b = RandValue(ignores);
			int c;
			// if `c=2*x`, then `c` can't be the same symbol used in "count condition" if it is odd
			if (a == b) c = RandValue(ignores.Concat(countReq[2] % 2 == 0 ? new int[] { a } : new int[] { a, countReq[1] }).ToArray());
			// otherwise use the single last symbol that was unused in transformation as a source and is not in left side of the equation
			else c = RandValue(ignores.Concat(new int[] { a, b }).ToArray());
			equation = new int[] { 3, a, b, c };
		}
		int transformationsCount = 0;
		int equationsCount = 0;
		for (int stageIndex = 0; stageIndex < STAGES; stageIndex++) {
			if (transformationsCount < 2 && (equationsCount == 2 || Random.Range(0, 2) == 0)) {
				Rules[stageIndex] = transformationsCount == 0 ? simpleTransformation : doubleTransformation;
				transformationsCount += 1;
			} else if (equationsCount < 2) {
				Rules[stageIndex] = equationsCount == 0 ? countReq : equation;
				equationsCount += 1;
			} else throw new NotImplementedException();
		}
	}

	private bool IsSolvable(int[][] grid, out List<Vector2Int> transformedPositions) {
		int[][] validationGrid = Enumerable.Range(0, GRID_SIZE.x).Select(x => Enumerable.Range(0, GRID_SIZE.y).Select(y => grid[x][y] < 0 ? -1 : 0).ToArray()).ToArray();
		for (int stage = 0; stage <= StageIndex; stage++) {
			switch (Rules[stage][0]) {
				case 0: ApplyTransformation(Rules[stage][1], Rules[stage][2], validationGrid, grid); break;
				case 1:
					ApplyTransformation(Rules[stage][1], Rules[stage][2], validationGrid, grid, swap: true);
					ApplyTransformation(Rules[stage][3], Rules[stage][4], validationGrid, grid);
					break;
			}
		}
		transformedPositions = new List<Vector2Int>();
		Queue<Vector2Int> freePositions = new Queue<Vector2Int>();
		for (int x = 0; x < GRID_SIZE.x; x++) for (int y = 0; y < GRID_SIZE.y; y++) {
			if (validationGrid[x][y] > 0) transformedPositions.Add(new Vector2Int(x, y));
			else if (validationGrid[x][y] == 0) freePositions.Enqueue(new Vector2Int(x, y));
		}
		int strictCountValue = -1;
		for (int stage = 0; stage <= StageIndex; stage++) {
			switch (Rules[stage][0]) {
				case 2: {
						int count = validationGrid.Sum(row => row.Count(v => v == Rules[stage][1]));
						int diff = Rules[stage][2] - count;
						if (diff < 0) return false;
						if (diff > freePositions.Count) return false;
						for (int i = 0; i < diff; i++) {
							Vector2Int pos = freePositions.Dequeue();
							validationGrid[pos.x][pos.y] = Rules[stage][1];
						}
						strictCountValue = Rules[stage][1];
						break;
					}
				case 3: {
						int countA = validationGrid.Sum(row => row.Count(v => v == Rules[stage][1]));
						int countB = validationGrid.Sum(row => row.Count(v => v == Rules[stage][2]));
						int countC = validationGrid.Sum(row => row.Count(v => v == Rules[stage][3]));
						int leftSum = countA + countB;
						int diff = leftSum - countC;
						int[] add = new int[] { 0, 0, 0 };
						if (diff < 0) {
							if (Rules[stage][1] == Rules[stage][2]) {
								if (Rules[stage][1] == strictCountValue) return false;
								if (diff % 2 == 0) add[0] += -diff / 2;
								else {
									if (Rules[stage][3] == strictCountValue) return false;
									add[0] += (-diff + 1) / 2;
									add[2] += 1;
								}
							} else add[Rules[stage][1] == strictCountValue ? 1 : 0] += -diff;
						} else if (diff > 0) {
							if (Rules[stage][3] == strictCountValue) return false;
							add[2] += diff;
						}
						if (add.Sum() > freePositions.Count) return false;
						for (int symbolIndex = 0; symbolIndex < 3; symbolIndex++) {
							for (int i = 0; i < add[symbolIndex]; i++) {
								Vector2Int pos = freePositions.Dequeue();
								validationGrid[pos.x][pos.y] = Rules[stage][symbolIndex + 1];
							}
						}
						break;
					}
				default: break;
			}
		}
		return true;
	}

	private int RandValue() { return RandValue(new int[0]); }
	private int RandValue(int ignore) { return RandValue(new int[] { ignore }); }
	private int RandValue(int[] ignore = null, bool includeEmpty = false) {
		if (ignore == null) return includeEmpty ? Random.Range(0, VALUES + 1) : Random.Range(0, VALUES) + 1;
		if (ignore.Length > 1) {
			// ensure list is unique and sorted
			ignore = new HashSet<int>(ignore).ToArray();
			Array.Sort(ignore);
		}
		// we can also check that `ignore` is [1-VALUES], but whatever...
		// also if ignore is ALL values in [1-VALUES] function returns `VALUES+1`, but idc
		// since this function is private and all usages don't invalidates these two checks
		int variants = VALUES - ignore.Length;
		if (includeEmpty) variants += 1;
		int res = Random.Range(0, variants);
		if (!includeEmpty) res += 1;
		foreach (int v in ignore) if (res >= v) res += 1;
		return res;
	}

	private void ApplyTransformation(int from, int to, int[][] validationGrid, int[][] sourceGrid, bool swap = false) {
		for (int x = 0; x < GRID_SIZE.x; x++) for (int y = 0; y < GRID_SIZE.y; y++) {
			if (validationGrid[x][y] == from || (validationGrid[x][y] == 0 && sourceGrid[x][y] == from)) validationGrid[x][y] = to;
			else if (swap && (validationGrid[x][y] == to || (validationGrid[x][y] == 0 && sourceGrid[x][y] == to))) validationGrid[x][y] = from;
		}
	}

	private string CoordToString(int x, int y) { return ((char)('A' + x)).ToString() + (GRID_SIZE.y - y).ToString(); }
}
