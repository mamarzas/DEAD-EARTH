using UnityEngine;

namespace DeadEarth.Audio
{
    /// <summary>
    /// One shared sound interface for every embodied character. It contains no character
    /// names, factions or model assumptions: Ajax, allies, enemies and future NPCs all use
    /// the same listener-relative propagation and spectral fade path.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAudioEmitter : MonoBehaviour
    {
        public Vector3 MouthPosition => transform.position + Vector3.up * 1.48f;
        public Vector3 ChestPosition => transform.position + Vector3.up * 1.05f;

        public static CharacterAudioEmitter Ensure(GameObject actor)
        {
            if (!actor) return null;
            CharacterAudioEmitter emitter = actor.GetComponent<CharacterAudioEmitter>();
            return emitter ? emitter : actor.AddComponent<CharacterAudioEmitter>();
        }

        public bool PlayOneShot(
            string manifestId,
            AudioBusId bus,
            AudioSoundProfile profile,
            float volume = 1f,
            float minDistance = 1f,
            float maxDistance = 40f,
            Vector3? worldPosition = null)
        {
            DeadEarthAudioDirector director = DeadEarthAudioDirector.EnsureInstance();
            if (!director) return false;
            return director.PlayManifest3D(
                manifestId,
                worldPosition ?? ChestPosition,
                bus,
                volume,
                minDistance,
                maxDistance,
                transform,
                profile);
        }

        public bool PlayWeaponFire(string weaponId, Vector3 muzzlePosition, float maximumAudibleDistance = 300f)
        {
            DeadEarthAudioDirector director = DeadEarthAudioDirector.EnsureInstance();
            return director && director.PlayWeaponFire(weaponId, muzzlePosition,
                maximumAudibleDistance, transform);
        }

        public bool PlayWeaponCue(
            string weaponId,
            string cueName,
            AudioBusId bus,
            AudioSoundProfile profile,
            float volume,
            float minDistance,
            float maxDistance,
            Vector3? worldPosition = null)
        {
            DeadEarthAudioDirector director = DeadEarthAudioDirector.EnsureInstance();
            return director && director.PlayWeaponCue(weaponId, cueName,
                worldPosition ?? ChestPosition, bus, profile, volume,
                minDistance, maxDistance, transform);
        }

        public AudioSource PlayClip(
            AudioClip clip,
            AudioBusId bus,
            AudioSoundProfile profile,
            float volume = 1f,
            float minDistance = 1f,
            float maxDistance = 40f,
            float pitch = 1f,
            bool loop = false,
            Vector3? worldPosition = null)
        {
            DeadEarthAudioDirector director = DeadEarthAudioDirector.EnsureInstance();
            if (!director || !clip) return null;
            return director.PlayClip3D(
                clip,
                worldPosition ?? ChestPosition,
                bus,
                volume,
                minDistance,
                maxDistance,
                profile,
                transform,
                pitch,
                loop);
        }

        /// <summary>Redirects a legacy AudioSource clip into the shared spatial voice pool.</summary>
        public AudioSource PlaySource(
            AudioSource legacySource,
            AudioBusId bus,
            AudioSoundProfile profile,
            float maxDistance = 40f,
            Vector3? worldPosition = null,
            bool loopOverride = false)
        {
            if (!legacySource || !legacySource.clip) return null;
            Vector3 position = worldPosition ?? legacySource.transform.position;
            bool loop = loopOverride || legacySource.loop;
            AudioSource routed = PlayClip(
                legacySource.clip,
                bus,
                profile,
                legacySource.volume,
                Mathf.Max(0.3f, legacySource.minDistance),
                maxDistance,
                legacySource.pitch,
                loop,
                position);
            if (routed) legacySource.Stop();
            return routed;
        }

        public bool StopRouted(AudioSource routedSource, AudioClip expectedClip)
        {
            DeadEarthAudioDirector director = DeadEarthAudioDirector.Instance;
            return director && director.StopSource(routedSource, expectedClip, transform);
        }
    }
}