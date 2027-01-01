namespace Gutrot
{
    /// <summary>Every number that decides how he feels. Speeds, times, distances and the camera. One line of plain words each.</summary>
    public static class Feel
    {
        // Him: moving and dodging
        public const float Top = 6f; // Run speed, metres per second.
        public const float Reach = 0.08f; // Time to reach full run speed, seconds.
        public const float RollTime = 0.28f; // A dodge step lasts this long, seconds.
        public const float SafeTime = 0.18f; // A dodge is safe for the first part, seconds.
        public const float BufferTime = 0.15f; // A pressed button is remembered this long, seconds.
        public const float ChainWindow = 0.36f; // Time after a hit to chain the next light attack, seconds.
        public const float FallTime = 0.55f; // Time to fall into water or a gap, seconds.
        public const float DeathTime = 1f; // Time from death to standing again, seconds.
        public const float Radius = 0.28f; // His body radius, metres.
        public const int RunFrames = 8; // Run animation frames in a full stride.
        public const float SkidTime = 0.12f; // Turning at speed skids for this long, seconds.
        public const float SprintTime = 1.2f; // Running this long starts a sprint, seconds.
        public const float SprintSpeed = 7.5f; // Sprint speed, metres per second.
        public const float BlinkChain = 0.3f; // Second dodge within this time blinks, seconds.
        public const float BlinkDist = 3.5f; // Blink distance, metres.
        public const float PetalHide = 0.5f; // Blink hides him in petals this long, seconds.
        public const float BlinkGap = 0.8f; // Time after hiding before the next blink, seconds.
        public const float GrazeWindow = 0.12f; // Dodge this close before a hit grazes, seconds.
        public const float CounterTime = 1f; // A graze makes the next hit double for this long, seconds.
        public const int Full = 5; // Petals in a full life.

        // Him: acting and being hit
        public const float OpenMax = 0.8f; // Longest the mouth stays open, seconds.
        public const float WhiffTime = 0.35f; // Open mouth with nothing in it lasts this long, seconds.
        public const float PerfectWindow = 0.15f; // Opening within this time of a hit is perfect, seconds.
        public const float Mouth = 60f; // Half the swallow cone in degrees, 120 degrees total.
        public const float MouthWalk = 0.9f; // Walking speed with the mouth open, times run speed.
        public const float BlastRadius = 3f; // Swallow-and-dodge blast radius, metres.
        public const float BlastBack = 4f; // Swallow-and-dodge throws him back, metres.
        public const float PlungeRadius = 2f; // Plunge landing knocks down everyone within this, metres.
        public const float FlinchTime = 0.2f; // Light hit flinch, seconds.
        public const float DownTime = 0.6f; // Heavy hit knocks him down this long, seconds.
        public const float HitSafe = 0.6f; // Time he cannot be hit again after a hit, seconds.
        public const float BlinkBeat = 0.1f; // Blink lasts this long, seconds.
        public const float RiseBeat = 0.2f; // Last part of being down is rising, seconds.

        // Him: small motion rules
        public const float RollSpeed = 9f; // Dodge step speed, metres per second.
        public const float Gravity = 30f; // Downward acceleration in the air, metres per second squared.
        public const float FallBack = 0.45f; // Safe spot distance from a fall edge, metres.
        public const float FallSafe = 0.22f; // Time without falling after a fall, seconds.
        public const float FallHurt = 0.35f; // Flinch time after a fall, seconds.
        public const float HitKnockHeavy = 1.6f; // Heavy hit pushes him this far, metres.
        public const float HitKnockLight = 0.35f; // Light hit pushes him this far, metres.
        public const float HitPushHeavy = 0.55f; // Heavy hit adds this much of its push to him.
        public const float HitPushLight = 0.3f; // Light hit adds this much of its push to him.
        public const float PlungeWind = 0.04f; // Plunge wind-up, seconds.
        public const float PlungeLive = 5f; // Plunge stays live this long, seconds.
        public const float PlungeBack = 0.08f; // Plunge recovery, seconds.
        public const int PlungeMinHurt = 2; // Plunge does at least this much damage.
        public const float MoveWindupScale = 0.45f; // Move speed during wind-up, times normal.
        public const float MoveActiveScale = 0.12f; // Move speed during the active swing, times normal.
        public const float MoveRecoverScale = 0.7f; // Move speed during recovery, times normal.
        public const float OpenWhiffScale = 0.5f; // Extra slow while open on nothing, times normal.
        public const float MaxSpeed = 14f; // Hard speed cap, metres per second.
        public const float TurnSnap = 14f; // How fast facing follows a turn, per second.
        public const float SkidMinMove = 0.16f; // Move input needed to count as moving, squared.
        public const float SkidMinSpeed = 0.6f; // Fraction of run speed needed to skid-turn.
        public const float SkidDot = -0.6f; // Facing dot below this starts a skid.
        public const float FaceMinMove = 0.04f; // Move input needed to face while idle, squared.
        public const float BlinkMin = 0.3f; // Blink closer than this becomes a step, metres.
        public const float RunPoseSpeed = 0.35f; // Speed squared above which he looks like running.
        public const int LandSteps = 8; // Steps used when checking where a knock-back can land.

        // Weapon: hold times. The jaw's heavy is a long bite. Rib and bell heavies come sooner.
        public const float HoldRib = 0.16f; // Hold time before the rib hook heavy attack, seconds.
        public const float HoldBell = 0.18f; // Hold time before the bone bell heavy attack, seconds.
        public const float HoldJaw = 0.7f; // Hold time before the jawbone heavy attack, seconds.
        public const float LightStop = 0.05f; // Hit stop on a light blow, seconds.
        public const float HeavyStop = 0.10f; // Hit stop on a heavy blow, seconds.
        public const float FinishStop = 0.14f; // Hit stop when a finisher lands, seconds.
        public const float FinishTime = 0.7f; // Swallowing a finished foe takes this long, seconds.
        public const float FinishReach = 1.4f; // He must be this close to swallow a marked foe, metres.
        public const float AimBend = 20f; // An attack may turn toward a foe by this much, degrees.
        public const float StepMin = 0.4f; // Shortest attack step, metres.
        public const float StepMax = 1.2f; // Longest attack step, metres.
        public const float ShockRadius = 2.5f; // Jaw slam shockwave, metres.
        public const float PullIn = 1f; // Rib spin pulls everyone this far in, metres.
        public const float HaltRadius = 6f; // Bell tool stops foes inside this, metres.
        public const float HaltTime = 1f; // Bell tool hold, seconds.
        public const float ClampDist = 5f; // Jaw tool pulls him this far, metres.
        public const float BeatTime = 0.5f; // Bell ring closes on this beat, seconds.
        public const float BeatWindow = 0.08f; // A hit this close to the close is on the beat, seconds.
        public const float LowLife = 0.15f; // A foe this hurt, or stunned, can be swallowed.
        public const float RunSpeed = 0.7f; // Fraction of run speed that counts as a running attack.

        // Weapon: rib hook, light 1 (a long poke)
        public const float Rib1Wind = 0.10f, Rib1Live = 0.06f, Rib1Back = 0.08f;
        public const float Rib1Reach = 2.40f, Rib1Arc = 70f, Rib1Push = 2.4f, Rib1Freeze = 0.05f;
        public const int Rib1Hurt = 1;
        public const float Rib1Step = 0.45f;
        // Weapon: rib hook, light 2 (a wide reap)
        public const float Rib2Wind = 0.14f, Rib2Live = 0.10f, Rib2Back = 0.14f;
        public const float Rib2Reach = 2.20f, Rib2Arc = 200f, Rib2Push = 3.4f, Rib2Freeze = 0.05f;
        public const int Rib2Hurt = 1;
        public const float Rib2Step = 0.55f;
        // Weapon: rib hook, light 3 (a full spin that pulls in)
        public const float Rib3Wind = 0.18f, Rib3Live = 0.12f, Rib3Back = 0.16f;
        public const float Rib3Reach = 2.05f, Rib3Arc = 360f, Rib3Push = 1.2f, Rib3Freeze = 0.05f;
        public const int Rib3Hurt = 1;
        public const float Rib3Step = 0.40f;
        // Weapon: rib hook, heavy (throw and yank)
        public const float RibHeavyWind = 0.16f, RibHeavyLive = 0.12f, RibHeavyBack = 0.18f;
        public const float RibHeavyReach = 0f, RibHeavyArc = 0f, RibHeavyPush = 6f, RibHeavyFreeze = 0.10f;
        public const int RibHeavyHurt = 1;
        public const float RibHeavyStep = 0.40f;
        // Weapon: rib hook, running (slide and cut)
        public const float RibRunWind = 0.12f, RibRunLive = 0.10f, RibRunBack = 0.14f;
        public const float RibRunReach = 1.70f, RibRunArc = 80f, RibRunPush = 4.5f, RibRunFreeze = 0.05f;
        public const int RibRunHurt = 1;
        public const float RibRunStep = 1.20f;
        // Weapon: rib hook, tool (grapple to a ledge or a big body)
        public const float RibSecondWind = 0.14f, RibSecondLive = 0.10f, RibSecondBack = 0.16f;
        public const float RibSecondReach = 0f, RibSecondArc = 0f, RibSecondPush = 0f, RibSecondFreeze = 0.05f;
        public const int RibSecondHurt = 0;
        public const float RibSecondStep = 0.40f;

        // Weapon: jawbone, light 1 (a huge side sweep)
        public const float Jaw1Wind = 0.22f, Jaw1Live = 0.16f, Jaw1Back = 0.28f;
        public const float Jaw1Reach = 1.65f, Jaw1Arc = 120f, Jaw1Push = 7.2f, Jaw1Freeze = 0.05f;
        public const int Jaw1Hurt = 2;
        public const float Jaw1Step = 0.50f;
        // Weapon: jawbone, light 2 (a backhand)
        public const float Jaw2Wind = 0.28f, Jaw2Live = 0.16f, Jaw2Back = 0.26f;
        public const float Jaw2Reach = 1.75f, Jaw2Arc = 100f, Jaw2Push = 7.8f, Jaw2Freeze = 0.05f;
        public const int Jaw2Hurt = 2;
        public const float Jaw2Step = 0.55f;
        // Weapon: jawbone, light 3 (overhead slam and shockwave)
        public const float Jaw3Wind = 0.34f, Jaw3Live = 0.18f, Jaw3Back = 0.30f;
        public const float Jaw3Reach = 1.50f, Jaw3Arc = 80f, Jaw3Push = 9f, Jaw3Freeze = 0.05f;
        public const int Jaw3Hurt = 2;
        public const float Jaw3Step = 0.60f;
        // Weapon: jawbone, heavy (bite and hold)
        public const float JawHeavyWind = 0.32f, JawHeavyLive = 0.18f, JawHeavyBack = 0.34f;
        public const float JawHeavyReach = 1.90f, JawHeavyArc = 55f, JawHeavyPush = 8f, JawHeavyFreeze = 0.10f;
        public const int JawHeavyHurt = 2;
        public const float JawHeavyStep = 0.70f;
        // Weapon: jawbone, running (shoulder, then uppercut)
        public const float JawRunWind = 0.24f, JawRunLive = 0.14f, JawRunBack = 0.26f;
        public const float JawRunReach = 1.45f, JawRunArc = 70f, JawRunPush = 8.2f, JawRunFreeze = 0.05f;
        public const int JawRunHurt = 2;
        public const float JawRunStep = 1.10f;
        // Weapon: jawbone, tool (clamp the floor and pull)
        public const float JawSecondWind = 0.30f, JawSecondLive = 0.16f, JawSecondBack = 0.28f;
        public const float JawSecondReach = 0f, JawSecondArc = 0f, JawSecondPush = 0f, JawSecondFreeze = 0.05f;
        public const int JawSecondHurt = 0;
        public const float JawSecondStep = 0.40f;

        // Weapon: bone bell, light 1 (a swing)
        public const float Bell1Wind = 0.16f, Bell1Live = 0.10f, Bell1Back = 0.16f;
        public const float Bell1Reach = 1.80f, Bell1Arc = 70f, Bell1Push = 2.0f, Bell1Freeze = 0.05f;
        public const int Bell1Hurt = 1;
        public const float Bell1Step = 0.40f;
        // Weapon: bone bell, light 2 (a swing back)
        public const float Bell2Wind = 0.18f, Bell2Live = 0.10f, Bell2Back = 0.15f;
        public const float Bell2Reach = 1.90f, Bell2Arc = 100f, Bell2Push = 2.3f, Bell2Freeze = 0.05f;
        public const int Bell2Hurt = 1;
        public const float Bell2Step = 0.45f;
        // Weapon: bone bell, light 3 (a high slam)
        public const float Bell3Wind = 0.22f, Bell3Live = 0.12f, Bell3Back = 0.18f;
        public const float Bell3Reach = 1.55f, Bell3Arc = 48f, Bell3Push = 3.1f, Bell3Freeze = 0.05f;
        public const int Bell3Hurt = 1;
        public const float Bell3Step = 0.50f;
        // Weapon: bone bell, heavy (a whirl that blocks small shots)
        public const float BellHeavyWind = 0.24f, BellHeavyLive = 0.16f, BellHeavyBack = 0.20f;
        public const float BellHeavyReach = 1.90f, BellHeavyArc = 360f, BellHeavyPush = 2.6f, BellHeavyFreeze = 0.10f;
        public const int BellHeavyHurt = 1;
        public const float BellHeavyStep = 0.40f;
        // Weapon: bone bell, running (throw the bell and follow)
        public const float BellRunWind = 0.18f, BellRunLive = 0.12f, BellRunBack = 0.18f;
        public const float BellRunReach = 0.80f, BellRunArc = 40f, BellRunPush = 3.2f, BellRunFreeze = 0.05f;
        public const int BellRunHurt = 1;
        public const float BellRunStep = 0.90f;
        // Weapon: bone bell, tool (one ring, everyone nearby stops)
        public const float BellSecondWind = 0.20f, BellSecondLive = 0.12f, BellSecondBack = 0.16f;
        public const float BellSecondReach = 0f, BellSecondArc = 0f, BellSecondPush = 0f, BellSecondFreeze = 0.05f;
        public const int BellSecondHurt = 0;
        public const float BellSecondStep = 0.40f;

        // Weapon: rib hook
        public const float HookSpeed = 18f; // Rib hook flight speed, metres per second.
        public const float HookLife = 0.45f; // Rib hook flies this long before falling, seconds.
        public const float HookPull = 15f; // Rib hook pull speed, metres per second.
        public const float HookGrab = 0.75f; // Rib hook stops pulling a small foe at this distance, metres.
        public const float HookHome = 0.7f; // Hook stops pulling him at this distance, metres.
        public const float HookMax = 1.3f; // Hook pull never lasts longer, seconds.
        public const float HookBite = 0.45f; // Hook bites a ring within this distance, metres.
        public const float HookCatch = 0.7f; // Hook catches a foe within this distance, metres.
        public const float HookWall = 0.05f; // Hook wall test radius, metres.

        // Weapon: jawbone
        public const float JawGrabTime = 0.36f; // Jaw grab holds before tearing, seconds.
        public const float JawPull = 1.2f; // Jaw grab pulls the foe this fast, metres per second.
        public const float JawBitePush = 4.5f; // Jaw bite push on the foe, units.
        public const float JawBiteFreeze = 0.09f; // Jaw bite hit-stop, seconds.
        public const float JawShotSpeed = 16f; // Torn part flight speed, metres per second.
        public const float JawShotReach = 0.28f; // Torn part can be swallowed this far beyond body radius, metres.
        public const float JawShotLife = 0.7f; // Torn part flies this long, seconds.
        public const float JawShotHit = 4.2f; // Torn part power when swallowed, units.
        public const float JawShotFoe = 5.5f; // Torn part push on another foe, units.

        // Weapon: bone bell spores
        public const int SporeLight = 4; // Spores dropped by a light bell swing.
        public const int SporeHeavy = 7; // Spores dropped by a heavy bell swing.
        public const float SporeSpread = 0.32f; // Side gap between light bell spores, metres.
        public const float SporeHeavySpread = 0.55f; // Side gap between heavy bell spores, metres.
        public const float SporeStart = 0.7f; // First bell spore lands this far ahead, metres.
        public const float SporeStep = 0.55f; // Distance between light bell spores, metres.
        public const float SporeHeavyStep = 0.45f; // Distance between heavy bell spores, metres.
        public const float SporeTouch = 0.35f; // Spore sticks to a foe within this bonus radius, metres.
        public const float SporeMine = 0.45f; // Spore arms as a mine after this time, seconds.
        public const float SporePop = 0.07f; // Time between spore pops, seconds.
        public const float SporeMineEnemy = 0.55f; // A foe triggers a mine within this distance, metres.
        public const float SporeMineHero = 0.45f; // He triggers a mine within this distance, metres.
        public const float SporeMinePush = 3.2f; // Mine power, units.
        public const float SporeBlast = 0.85f; // Pop damages foes within this distance, metres.
        public const float SporeBlastPush = 3.4f; // Pop push, units.
        public const float SporeBlastFreeze = 0.06f; // Pop hit-stop, seconds.

        // Weapon: spit flight
        public const float GulpStoneSpeed = 9.5f; // Spat stone base speed, metres per second.
        public const float GulpStonePower = 0.25f; // Spat stone extra speed per power.
        public const float GulpJawSpeed = 15f; // Spat jaw speed, metres per second.
        public const float GulpSporeSpeed = 6.2f; // Spat spore cloud speed, metres per second.
        public const float GulpBoltSpeed = 12f; // Spat bolt base speed, metres per second.
        public const float GulpBoltPower = 0.15f; // Spat bolt extra speed per power.
        public const float GulpStart = 0.45f; // Spit starts this far in front of him, metres.
        public const float GulpHitStep = 4.5f; // Power per extra hit, units.
        public const float CloudDrift = 0.22f; // Time the spore cloud drifts before stopping, seconds.
        public const float CloudDrag = 16f; // Spore cloud slow-down rate, metres per second squared.
        public const float CloudLife = 1.35f; // Spore cloud lasts this long, seconds.
        public const float CloudGrow = 0.16f; // Time the cloud grows to full size, seconds.
        public const float CloudFrom = 0.85f; // Cloud radius at birth, metres.
        public const float CloudTo = 1.85f; // Cloud full radius, metres.
        public const float CloudSlowBase = 0.72f; // Cloud slow factor before power.
        public const float CloudSlowPower = 0.045f; // Cloud slow factor loss per power.
        public const float CloudSlowMin = 0.22f; // Cloud slow factor floor.
        public const float CloudSlowMax = 0.62f; // Cloud slow factor ceiling.
        public const float StoneLife = 1.05f; // Rolled stone lives this long, seconds.
        public const float StoneRadius = 0.42f; // Stone hits within this bonus radius, metres.
        public const float StoneStun = 0.55f; // Stone knocks a foe down this long, seconds.
        public const float StoneWall = 0.3f; // Stone wall test radius, metres.
        public const float JawSearch = 0.62f; // Spat jaw snaps at a foe within this bonus radius, metres.
        public const float JawFlight = 0.48f; // Spat jaw flies this long before missing, seconds.
        public const float JawHold = 1.2f; // Spat jaw holds a foe this long, seconds.
        public const float JawWall = 0.2f; // Spat jaw wall test radius, metres.
        public const float BoltHit = 0.28f; // Spat bolt hit bonus radius, metres.
        public const float BoltLife = 0.6f; // Spat bolt lives this long, seconds.

        // Test room dummies
        public const float DummyStrikeEvery = 2f; // A striking dummy's whole strike cycle, seconds.
        public const float DummyTell = 0.6f; // A striking dummy's warning before the blow, seconds.
        public const float DummyReach = 2f; // A striking dummy hits within this distance, metres.
        public const float DummyArc = 70f; // A striking dummy hits within this half-angle, degrees.
        public const float DummyPush = 3.4f; // A striking dummy's hit power, units.
        public const float DummyWalkRadius = 2f; // A walking dummy circles him at this distance, metres.
        public const float DummyWalkSpeed = 1.4f; // A walking dummy's speed, metres per second.
        public const float DummyWalkPull = 1.6f; // How hard a walking dummy returns to its circle.
        public const float ReachShow = 0.3f; // Time a swing's reach stays drawn on the floor, seconds.

        // Camera
        public const float CamYaw = 45f; // Camera turns 45 degrees, never changed.
        public const float CamPitch = 42f; // Camera tilts 42 degrees, never changed.
        public const float CamSize = 7.2f; // Default view half-height, metres.
        public const float CamSizeSmall = 6.2f; // Smaller test view half-height, metres.
        public const float CamSizeBig = 8.4f; // Bigger test view half-height, metres.
        public const float CamBack = 60f; // Camera distance back along its view, metres.
        public const float CamNear = 0.5f; // Near clip plane, metres.
        public const float CamFar = 150f; // Far clip plane, metres.
        public const float CamLag = 0.12f; // Slowest follow time constant, seconds.
        public const float CamLead = 1.2f; // Look ahead of his run at full speed, metres.
        public const float CamShake = 0.15f; // Most the camera may shake from its place, metres.
        public const float CamKickBase = 0.03f; // Smallest brief hit shake, metres.
        public const float CamKickGain = 0.6f; // Extra shake per hit amount, metres.
        public const float CamKickUp = 0.4f; // Part of a forward hit shake that goes up, times normal.
        public const float CamKickDecay = 0.11f; // Shake fades with this time constant, seconds.
        public const float CamFocusHeight = 0.4f; // Focus this far above his feet, metres.
    }
}
