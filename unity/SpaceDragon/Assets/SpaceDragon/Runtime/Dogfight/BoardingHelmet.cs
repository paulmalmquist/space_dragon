using SpaceDragon.Family;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // Keep the existing boarding API for the flight rig and its workshop checks.
    public sealed class BoardingHelmet
    {
        readonly FamilyHelmet helmet;
        public Transform Root => helmet.Root;

        public BoardingHelmet(string member, Transform parent, Material lit, byte[] data) =>
            helmet = new FamilyHelmet(member, parent, lit, data);

        public void Release() => helmet.Release();
    }
}
