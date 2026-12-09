using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CellComponent : MonoBehaviour {
	public Renderer BackgroundRenderer;
	public TextMesh TextMesh;
	public KMSelectable Selectable;

	public int Value;

	public bool Active { set { BackgroundRenderer.gameObject.SetActive(value); } }
	public string Text { set { TextMesh.text = value.ToString(); } }
}
