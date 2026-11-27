#ifndef VOXEL_DISPLACEMENT
#define VOXEL_DISPLACEMENT

#include "Packages/com.ivan_dev0.prototunity/Runtime/MarchingCubesMeshGenerator/MeshVoxel/Compute/ImmutableVoxelBuffer.hlsl"

static const float2 windDirection = float2(1, 1);
static const float windStrength = 0.05f;
static const float windSpeed = 1.0f;
static const float windWaveLength = 15.0f;

void GetVoxelPositionWave_float(uint instanceId, float3 positionWS, float time, out float3 movedPosition)
{
    float3 centerPosition = voxelPositionWS(voxels[instanceId]);

    float offset = dot(centerPosition.xz, normalize(windDirection));
    float angularWaveNumber = 2 * 3.14f / windWaveLength;
    float y = windStrength * sin(angularWaveNumber * (offset - windSpeed * time));
    movedPosition = positionWS + float3(0, y, 0);
}

#endif
