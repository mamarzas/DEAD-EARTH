using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.Combat;

namespace DeadEarth.Audio
{
    /// <summary>
    /// Ajax's internal physiological sound layer. It uses breath-only assets and heartbeat
    /// textures; it deliberately does not synthesize dialogue, grunts, pain acting or words.
    /// Footsteps stay in FieldAudio so player/enemy events are not double-triggered.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NeuroBodyAudio : MonoBehaviour
    {
        [SerializeField] private ThirdPersonExplorer movement;
        [SerializeField] private ActorEmbodiment embodiment;
        [SerializeField] private HealthComponent health;
        [SerializeField, Range(0f, 1f)] private float stress01 = 0.08f;
        [SerializeField, Range(0f, 1f)] private float fatigue01;
        [SerializeField] private bool aiming;
        [SerializeField] private bool submerged;
        [SerializeField] private bool oxygenCritical;
        [SerializeField, Min(1f)] private float recoverySeconds = 8f;

        private AudioSource breathSource, heartbeatSource, oneShotSource;
        private AudioClip calm, deep, run, aim, stealth, pant, chest, pressure;
        private AudioClip gasp, waterExit, cough, heavyExhale;
        private AudioClip hbRest, hbActive, hbStress, hbCritical;
        private AudioClip activeHeartbeat;
        private float bpm = 72f;
        private float lastBreathCue = -10f;
        private bool wasCarrying, wasSubmerged;

        private void Awake()
        {
            if (!movement) movement = GetComponent<ThirdPersonExplorer>();
            if (!embodiment) embodiment = GetComponent<ActorEmbodiment>();
            if (!health) health = GetComponent<HealthComponent>();

            breathSource = CreateInternalSource("Breathing_Loop");
            breathSource.loop = true;
            heartbeatSource = CreateInternalSource("Heartbeat_Loop");
            heartbeatSource.loop = true;
            oneShotSource = CreateInternalSource("Breath_OneShots");

            calm = Load("PLAYER/BREATHING", "BR_Calm_Nasal_Loop");
            deep = Load("PLAYER/BREATHING", "BR_DeepBreath");
            run = Load("PLAYER/BREATHING", "BR_PostRun_Loop");
            aim = Load("PLAYER/BREATHING", "BR_Aiming_Loop");
            stealth = Load("PLAYER/BREATHING", "BR_Stealth_Loop");
            pant = Load("PLAYER/BREATHING", "BR_Combat_Panting_Loop");
            chest = Load("PLAYER/BREATHING", "BR_ChestWound_Loop");
            pressure = Load("PLAYER/BREATHING", "BR_EnvPressure_Loop");
            gasp = Load("PLAYER/BREATHING", "BR_SuddenGasp");
            waterExit = Load("PLAYER/BREATHING", "BR_WaterExit_Gasp");
            cough = Load("PLAYER/BREATHING", "BR_Cough_Short");
            heavyExhale = Load("PLAYER/BREATHING", "BR_LiftHeavy_Exhale");
            hbRest = Load("PLAYER/HEARTBEAT", "HB_Resting_60_90BPM_Loop");
            hbActive = Load("PLAYER/HEARTBEAT", "HB_Active_90_120BPM_Loop");
            hbStress = Load("PLAYER/HEARTBEAT", "HB_HighStress_120_150BPM_Loop");
            hbCritical = Load("PLAYER/HEARTBEAT", "HB_Critical_150_180BPM_Loop");

            AudioClip[] expected =
            {
                calm, deep, run, aim, stealth, pant, chest, pressure,
                gasp, waterExit, cough, heavyExhale,
                hbRest, hbActive, hbStress, hbCritical
            };
            int missing = 0;
            for (int i = 0; i < expected.Length; i++)
                if (!expected[i]) missing++;

            if (missing > 0)
                Debug.LogWarning(
                    "NeuroBodyAudio: " + missing + "/" + expected.Length +
                    " breathing/heartbeat clips are unavailable. Import the AudioForge companion audio library; " +
                    "missing body sounds will not be replaced with unrelated SFX.", this);
        }

        private AudioSource CreateInternalSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.reverbZoneMix = 0f;
            source.dopplerLevel = 0f;
            return source;
        }

        private static AudioClip Load(string folder, string name)
        {
            var director = DeadEarthAudioDirector.EnsureInstance();
            return director ? director.LoadClip(folder, name) : null;
        }

        private void OnEnable()
        {
            if (health)
            {
                health.Damaged += OnDamaged;
                health.Healed += OnHealed;
            }
        }

        private void OnDisable()
        {
            if (health)
            {
                health.Damaged -= OnDamaged;
                health.Healed -= OnHealed;
            }
            if (breathSource) breathSource.Stop();
            if (heartbeatSource) heartbeatSource.Stop();
            if (oneShotSource) oneShotSource.Stop();
        }

        public void SetPhysiology(float stress, float fatigue, bool isAiming, bool isSubmerged, bool lowOxygen = false)
        {
            stress01 = Mathf.Clamp01(stress);
            fatigue01 = Mathf.Clamp01(fatigue);
            aiming = isAiming;
            submerged = isSubmerged;
            oxygenCritical = lowOxygen;
            if (wasSubmerged && !submerged) NotifyWaterExit();
            wasSubmerged = submerged;
        }

        private void Update()
        {
            if (embodiment)
            {
                ActorPhysiologySnapshot state = embodiment.Physiology;
                stress01 = state.Stress;
                fatigue01 = state.MuscleFatigue;
            }
            if (movement) aiming = movement.IsAiming;

            float speed = movement ? movement.GroundSpeed : embodiment ? embodiment.GroundSpeed : 0f;
            float hpLoss = health ? 1f - health.Normalized : 0f;
            float danger = Mathf.Clamp01(Mathf.Max(stress01 * 0.75f, hpLoss * 0.85f) + (speed > 4.8f ? 0.2f : 0f));
            float target = oxygenCritical || hpLoss > 0.72f ? Random.Range(152f, 178f) :
                danger > 0.6f ? Random.Range(122f, 149f) :
                speed > 1.2f || fatigue01 > 0.4f ? Random.Range(92f, 119f) :
                Random.Range(62f, 88f);
            bpm = Mathf.MoveTowards(bpm, target, Time.deltaTime * (target > bpm ? 20f : 100f / recoverySeconds));

            bool calmState = bpm < 96f && danger < 0.25f && fatigue01 < 0.25f;
            AudioClip heart = bpm < 92f ? hbRest : bpm < 122f ? hbActive : bpm < 152f ? hbStress : hbCritical;
            if (!calmState && heart)
            {
                if (activeHeartbeat != heart)
                {
                    heartbeatSource.Stop();
                    heartbeatSource.clip = heart;
                    activeHeartbeat = heart;
                }
                if (!heartbeatSource.isPlaying) heartbeatSource.Play();
                float bodyGain = DeadEarthAudioDirector.Instance
                    ? DeadEarthAudioDirector.Instance.GetBusVolume(AudioBusId.PLAYER_BODY) : 0.42f;
                heartbeatSource.volume = Mathf.Lerp(heartbeatSource.volume,
                    (0.08f + danger * 0.15f) * bodyGain, Time.deltaTime * 2f);
                heartbeatSource.pitch = Mathf.Clamp(bpm / 90f, 0.85f, 1.22f);
            }
            else
            {
                heartbeatSource.volume = Mathf.MoveTowards(heartbeatSource.volume, 0f, Time.deltaTime * 0.2f);
                if (heartbeatSource.volume <= 0.005f)
                {
                    heartbeatSource.Stop();
                    activeHeartbeat = null;
                }
            }

            ActorAction action = embodiment ? embodiment.CurrentAction : ActorAction.Idle;
            AudioClip wanted = calm;
            if (submerged) wanted = pressure ? pressure : chest;
            else if (health && health.Normalized < 0.4f) wanted = chest;
            else if (action == ActorAction.Crouch || action == ActorAction.Sit) wanted = stealth;
            else if (aiming || action == ActorAction.Alert) wanted = aim;
            else if (speed > 3.4f || fatigue01 > 0.35f) wanted = pant && fatigue01 > 0.7f ? pant : run;
            else if (fatigue01 > 0.15f) wanted = deep ? deep : calm;

            // Deep breath is a one-shot, so keep the loop on the calm bed instead.
            if (wanted == deep) wanted = calm;
            if (wanted && breathSource.clip != wanted)
            {
                breathSource.clip = wanted;
                breathSource.Play();
            }
            float breathGain = (0.12f + fatigue01 * 0.18f + (speed > 3f ? 0.12f : 0f)) *
                (aiming || action == ActorAction.Crouch ? 0.58f : 1f);
            float breathBusGain = DeadEarthAudioDirector.Instance
                ? DeadEarthAudioDirector.Instance.GetBusVolume(AudioBusId.PLAYER_BODY) : 0.42f;
            breathSource.volume = Mathf.Lerp(breathSource.volume,
                breathGain * breathBusGain, Time.deltaTime * 2f);
            breathSource.pitch = Mathf.Lerp(0.96f, 1.18f, fatigue01);

            bool carrying = action == ActorAction.Carry;
            if (carrying && !wasCarrying) NotifyHeavyLift();
            wasCarrying = carrying;

            if (submerged && oxygenCritical && Time.time - lastBreathCue > 3.5f)
            {
                PlayBreath(gasp ? gasp : waterExit, 0.7f);
                lastBreathCue = Time.time;
            }
        }

        private void OnDamaged(float current, float maximum, DamageInfo info)
        {
            float ratio = maximum > 0f ? info.Amount / maximum : 0.25f;
            stress01 = Mathf.Clamp01(stress01 + ratio * 2f);
            if (ratio > 0.18f) PlayBreath(gasp, 0.55f);
        }

        private void OnHealed(float amount)
        {
            NotifyDeepBreath();
        }

        public void NotifyHeavyLift() => PlayBreath(heavyExhale, 0.72f);
        public void NotifyWaterExit() => PlayBreath(waterExit, 0.9f);
        public void NotifyCough() => PlayBreath(cough, 0.68f);
        public void NotifyFatigueBreath() => PlayBreath(deep, 0.65f);
        public void NotifyDeepBreath() => PlayBreath(deep, 0.75f);

        private void PlayBreath(AudioClip clip, float gain)
        {
            if (!oneShotSource || !clip || Time.time - lastBreathCue < 0.3f) return;
            float bodyGain = DeadEarthAudioDirector.Instance
                ? DeadEarthAudioDirector.Instance.GetBusVolume(AudioBusId.PLAYER_BODY) : 0.42f;
            oneShotSource.PlayOneShot(clip, gain * bodyGain);
            lastBreathCue = Time.time;
        }
    }
}