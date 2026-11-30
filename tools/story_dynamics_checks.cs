using System;
using EchoQuest.Story;
using UnityEngine;

public static class StoryDynamicsChecks
{
    public static int Run()
    {
        int checks = 0;
        void Check(bool value, string name) { if (!value) throw new Exception(name); checks++; }
        void Invalid(Action action, string name)
        {
            bool rejected = false;
            try { action(); } catch (FormatException) { rejected = true; }
            Check(rejected, name);
        }
        var state = new StoryDynamics();
        Check(state.Grant("listened") && !state.Grant("listened"), "events are idempotent");
        state.Choose("question", "A"); state.Grant("choice:question:A");
        state.Choose("question", "B"); state.Grant("choice:question:B");
        Check(state.choices.Count == 1 && !state.Has("choice:question:A") && state.Has("choice:question:B"), "replace choice without farming events");
        var copy = state.Copy(); copy.Grant("extra");
        Check(!state.Has("extra") && copy.Has("listened"), "profile and replay snapshots are independent");
        var rules = StoryData.ParseStaging("id,richiede_evento,esclude_evento,raggio_orbita,angolo_orbita,arco_orbita\na,listened,,3,0,360\nb,,listened,,,\n");
        Check(state.Allows(rules["a"]) && !state.Allows(rules["b"]), "conditional dialogue");
        Check(!new StoryDynamics().Allows(rules["a"]) && new StoryDynamics().Allows(rules["b"]), "base dialogue when event absent");
        Invalid(() => StoryData.ParseStaging("id,raggio_orbita\na,-2\n"), "negative orbit rejected");
        Invalid(() => StoryData.ParseStaging("id,arco_orbita\na,nope\n"), "invalid orbit rejected");
        Invalid(() => StoryData.ParseStaging("id,raggio_orbita\na,NaN\n"), "nonfinite orbit rejected");
        var centre = new Vector3(5, 2, 8);
        var expected = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left, Vector3.forward };
        for (int i = 0; i < expected.Length; i++)
        {
            var position = WindTrajectory.Position(centre, 3, 0, 360, i / 4f);
            Check(Vector3.Distance(position, centre + expected[i] * 3) < .001f, "orbit quadrant " + i);
            Check(Mathf.Abs(Vector3.Distance(position, centre) - 3) < .001f, "constant orbit radius " + i);
        }
        var original = new InteractionSettings { Mode = InteractionMode.Battle, ShortExchange = false, Times = new[] { 0f, .6f }, Buttons = new[] { 1, 2 } };
        var challenge = ChallengeSettings.Resolve(original, ChallengeDifficulty.Challenge);
        Check(challenge.ShortExchange && !original.ShortExchange, "challenge uses one call without mutating authored data");
        var guided = ChallengeSettings.Resolve(challenge, ChallengeDifficulty.Guided);
        Check(!guided.ShortExchange && challenge.ShortExchange, "guided uses two calls without changing running attempt");
        state.difficulty = ChallengeDifficulty.Challenge;
        StoryDynamicsSession.Bind(state);
        StoryDynamicsSession.ResetDevelopment();
        Check(StoryDynamicsSession.Current.difficulty == ChallengeDifficulty.Standard && StoryDynamicsSession.Current.events.Count == 0, "development session reset");
        Check(challenge.Times == original.Times && challenge.Buttons == original.Buttons, "timing and notes unchanged");
        original.Attack = true;
        Check(ChallengeSettings.Supports(original), "memory rounds support difficulty");
        var memoryGuided = ChallengeSettings.Resolve(original, ChallengeDifficulty.Guided);
        Check(!memoryGuided.Attack && !memoryGuided.ShortExchange && original.Attack, "guided memory gets examples without mutating source");
        Check(ChallengeSettings.Resolve(original, ChallengeDifficulty.Challenge).Attack, "challenge memory keeps recall");
        original.Pieces.Add(("piece", new[] { 1, 2 }, new[] { 0f, .6f }));
        Check(ChallengeSettings.Supports(original), "piecewise rounds support difficulty");
        Check(ChallengeSettings.Resolve(original, ChallengeDifficulty.Challenge).Pieces.Count == 1, "pieces and their notes preserved");
        original.Attack = false; original.FreeAnswer = true;
        Check(!ChallengeSettings.Supports(original), "free answers preserve authored form");
        Check(ChallengeSettings.Resolve(original, ChallengeDifficulty.Standard).ShortExchange == original.ShortExchange, "standard unchanged");
        var unlockRule = StoryData.ParseStaging("id,sblocca_evento\nx,bonus:duet\n")["x"];
        Check(unlockRule.UnlockEvent == "bonus:duet", "unlock event read from staging");
        var earned = new StoryDynamics();
        earned.Grant("completed:x"); earned.Grant(unlockRule.UnlockEvent);
        earned.Grant("completed:x"); earned.Grant(unlockRule.UnlockEvent);
        Check(earned.events.Count == 2, "completion replay does not farm unlocks");
        Check(earned.Copy().Has("bonus:duet"), "bonus survives serialized snapshot");
        return checks;
    }
}
