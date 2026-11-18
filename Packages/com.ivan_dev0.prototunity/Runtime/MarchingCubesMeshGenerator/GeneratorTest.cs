using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public class GeneratorTest : MonoBehaviour {
		[SerializeField] protected PointsGenerator pointsGenerator;
		
		private void Awake() {
			StartCoroutine(CoroutineUtils.DelayForFrames(1, () => pointsGenerator.Generate()));
		}
	}
}