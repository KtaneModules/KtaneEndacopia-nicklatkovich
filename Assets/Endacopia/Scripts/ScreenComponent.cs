using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScreenComponent : MonoBehaviour {
	public Renderer Renderer;

	protected void Update() {
		Renderer.material.mainTextureOffset = -1 * (Vector2.up + Vector2.left) * (Time.time * 0.2f % 1f);
	}
}
