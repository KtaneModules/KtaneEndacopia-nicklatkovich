using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CellComponent : MonoBehaviour {
	public Renderer BackgroundRenderer;
	public KMHighlightable Highlightable;
	public TextMesh TextMesh;
	public KMSelectable Selectable;

	public int Value;

	public bool Active { set { UpdateActivity(value); } get { return _active; } } private bool _active;
	public string Text { set { TextMesh.text = (_text = value).ToString(); } get { return _text; } } private string _text;

	private void UpdateActivity(bool newValue) {
		_active = newValue;
		BackgroundRenderer.gameObject.SetActive(_active);
		Highlightable.gameObject.SetActive(_active);
	}
}
