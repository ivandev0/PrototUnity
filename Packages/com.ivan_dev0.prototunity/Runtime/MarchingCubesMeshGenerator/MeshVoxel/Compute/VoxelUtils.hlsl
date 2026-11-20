struct Voxel
{
    uint3 id;
};

Texture3D<float> points;
uint3 numPointsPerAxis;

#define AIR 0
#define GROUND 1
#define WATER 2
Texture3D<int> types;
int typeToRender;

float3 voxelPositionWS(Voxel voxel)
{
    return voxel.id - ((numPointsPerAxis - 1.0) * 0.5f);
}

uint voxelIdToIndex(Voxel voxel)
{
    return voxel.id.x + voxel.id.y * numPointsPerAxis.x + voxel.id.z * numPointsPerAxis.x * numPointsPerAxis.y;
}

int getVoxelType(Voxel voxel)
{
    return types[voxel.id]; 
}
