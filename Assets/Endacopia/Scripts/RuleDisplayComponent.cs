using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RuleDisplayComponent : MonoBehaviour {
	public const int TEXTURE_MAP_WIDTH = 7;
	public const int TEXTURE_MAP_HEIGHT = 5;
	public const float SYMBOLS_OFFSET = 10f;
	public static readonly string SYMBOLS = new string[] {
		"_!^%$*[",
		"SOLVED]",
		"NACPIs{",
		">~#+|r}",
		"0123456",
	}.Reverse().Join("");

	private const string TEXTURE_ID = "_MainTex";

	public RendererComponent SymbolPrefab;
	public Transform SymbolsContainer;

	private List<RendererComponent> Symbols = new List<RendererComponent>();

	public void UpdateString(string newValue) {
		Vector2[] textureOffsets = new Vector2[newValue.Length];
		foreach (KeyValuePair<int, char> it in newValue.Select((c, i) => new KeyValuePair<int, char>(i, c))) {
			int index = SYMBOLS.IndexOf(it.Value);
			if (index < 0) throw new System.Exception(string.Format("Failed to render symbol \"{0}\"", it.Value));
			Debug.Log(index);
			textureOffsets[it.Key] = new Vector2((float)(index % TEXTURE_MAP_WIDTH) / TEXTURE_MAP_WIDTH, (float)(index / TEXTURE_MAP_WIDTH) / TEXTURE_MAP_HEIGHT);
			Debug.Log(textureOffsets[it.Key]);
		}
		int oldSymbolsCount = Mathf.Min(Symbols.Count, textureOffsets.Length);
		foreach (RendererComponent symbolToDelete in Symbols.Skip(oldSymbolsCount)) Destroy(symbolToDelete.gameObject);
		Symbols = Symbols.Take(oldSymbolsCount).ToList();
		int newSymbolsCount = Mathf.Max(0, textureOffsets.Length - Symbols.Count);
		for (int i = 0; i < newSymbolsCount; i++) {
			RendererComponent newSymbol = Instantiate(SymbolPrefab);
			newSymbol.transform.parent = SymbolsContainer;
			// all local positions (and texture offsets) will be set after creation
			newSymbol.transform.localScale = Vector3.one;
			newSymbol.transform.localRotation = Quaternion.identity;
			Symbols.Add(newSymbol);
		}
		float leftSymbolPositionX = -(textureOffsets.Length - 1) / 2f * SYMBOLS_OFFSET;
		foreach (KeyValuePair<int, RendererComponent> it in Symbols.Select((s, i) => new KeyValuePair<int, RendererComponent>(i, s))) {
			it.Value.Renderer.material.SetTextureOffset(TEXTURE_ID, textureOffsets[it.Key]);
			it.Value.transform.localPosition = new Vector3(leftSymbolPositionX + it.Key * SYMBOLS_OFFSET, 0, 0);
		}
	}
}
