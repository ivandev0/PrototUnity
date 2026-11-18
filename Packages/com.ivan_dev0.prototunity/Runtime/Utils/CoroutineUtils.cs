using System;
using System.Collections;
using UnityEngine;

namespace PrototUnity.Utils {
	public static class CoroutineUtils {
		public static IEnumerator DelayForFrames(int frames, Action action) {
			for (var i = 0; i < frames; i++) { 
				yield return new WaitForEndOfFrame();
			}
			action();
		}
	}
}