#ifndef VOXEL_DISPLACEMENT
#define VOXEL_DISPLACEMENT

#include "Packages/com.ivan_dev0.prototunity/Runtime/MarchingCubesMeshGenerator/MeshVoxel/Compute/ImmutableVoxelBuffer.hlsl"

void GetVoxelPositionWave_float(
    uint instanceId, float3 positionWS, float time, 
    float2 windDirection, float windStrength, float windSpeed, float windWaveLength,
    out float3 movedPosition
)
{
    float3 centerPosition = voxelPositionWS(voxels[instanceId]);

    float offset = dot(centerPosition.xz, normalize(windDirection));
    float angularWaveNumber = 2 * 3.14f / windWaveLength;
    float y = windStrength * sin(angularWaveNumber * (offset - windSpeed * time));
    movedPosition = positionWS + float3(0, y, 0);
}

#endif
