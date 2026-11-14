using System.Runtime.InteropServices;
using JetBrains.Annotations;
using UnityEngine;

namespace PrototUnity.VoronoiGenerator.GpuRender {
	public class VoronoiShaderTest : MonoBehaviour {
		[SerializeField] private VoronoiGPURender voronoiGPURender;
		[SerializeField] private AbstractVoronoiComputeGenerator voronoiGenerator;

		private struct Voxel
		{
			Vector3Int id;

			public Voxel(Vector3Int id) {
				this.id = id;
			}
		};
		
		[SerializeField] private bool renderAll = true;
		[SerializeField] private Vector3Int[] ids;

		[CanBeNull] private ComputeBuffer buffer;
		
		private void Update() {
			buffer?.Release();

			if (renderAll) {
				var size = voronoiGenerator.Size.x * voronoiGenerator.Size.y * voronoiGenerator.Size.z;
				buffer = new ComputeBuffer(size, Marshal.SizeOf(typeof(Voxel)), ComputeBufferType.Structured);
				var allIds = new Voxel[size];
				for (var i = 0; i < voronoiGenerator.Size.x; i++) {
					for (var j = 0; j < voronoiGenerator.Size.y; j++) {
						for (var k = 0; k < voronoiGenerator.Size.z; k++) {
							var index = i + j * voronoiGenerator.Size.x + k * voronoiGenerator.Size.x * voronoiGenerator.Size.y;
							allIds[index] = new Voxel(new Vector3Int(i, j, k));
						}
					}
				}
				buffer.SetData(allIds);
				voronoiGPURender.SetSpecificIdsToRender(buffer);
			} else if (ids.Length == 0) {
				voronoiGPURender.SetSpecificIdsToRender(null);
			} else {
				buffer = new ComputeBuffer(ids.Length, Marshal.SizeOf(typeof(Voxel)));
				var filteredIds = new Voxel[ids.Length];
				for (var i = 0; i < ids.Length; i++) {
					filteredIds[i] = new Voxel(ids[i]);
				}
				buffer.SetData(filteredIds);
				voronoiGPURender.SetSpecificIdsToRender(buffer);
			}
		}
	}
}