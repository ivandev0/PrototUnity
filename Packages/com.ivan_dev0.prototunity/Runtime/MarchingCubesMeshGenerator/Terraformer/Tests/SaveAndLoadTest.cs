using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator.Terraformer.Tests {
	internal class SaveAndLoadTest : MonoBehaviour {
		[SerializeField] private PointsGenerator pointsGenerator;

		private PointsGenerator.ISaveData data;

		private void OnEnable() {
			data = null;
		}

		[ContextMenu("Save")]
		private void Save() {
			data = pointsGenerator.Save();
		}
		
		[ContextMenu("Load")]
		private void Load() {
			if (data == null) {
				Debug.Log("No data");
				return;
			}
			pointsGenerator.Load(data);
		}
	}
}