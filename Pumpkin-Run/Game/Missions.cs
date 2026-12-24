namespace PumpkinRun.Game;

public enum Goal { Distance, Candies, Stomps, Shots, Slides, Bosses, Combo, NearMisses, Powers }

public sealed class Mission
{
    public Goal Goal { get; set; }
    public int Target { get; set; }
    public int Progress { get; set; }
    public int Reward { get; set; }

    public string Description => Goal switch
    {
        Goal.Distance => $"Corra {Target} metros em uma única partida",
        Goal.Candies => $"Colete {Target} doces",
        Goal.Stomps => $"Pise em {Target} inimigos",
        Goal.Shots => $"Derrote {Target} inimigos com sementes",
        Goal.Slides => $"Escorregue {Target} vezes",
        Goal.Bosses => Target == 1 ? "Derrote 1 chefão" : $"Derrote {Target} chefões",
        Goal.Combo => $"Alcance um combo de {Target}",
        Goal.NearMisses => $"Escape por um triz {Target} vezes",
        _ => $"Pegue {Target} poderes"
    };
}

/// <summary>Mantém três missões ativas e troca cada uma ao ser concluída.</summary>
public sealed class MissionBoard(SaveData save, Random random)
{
    private static readonly (Goal Goal, int Target, int Step, int Reward)[] Templates =
    [
        (Goal.Distance, 400, 250, 40),
        (Goal.Candies, 60, 40, 30),
        (Goal.Stomps, 8, 6, 35),
        (Goal.Shots, 8, 6, 35),
        (Goal.Slides, 15, 10, 25),
        (Goal.Bosses, 1, 1, 70),
        (Goal.Combo, 6, 2, 45),
        (Goal.NearMisses, 5, 4, 30),
        (Goal.Powers, 4, 3, 30)
    ];

    public event Action<Mission>? Completed;

    public void Fill()
    {
        while (save.Missions.Count < 3) save.Missions.Add(Create());
    }

    /// <summary>Metas de partida única recomeçam do zero a cada corrida.</summary>
    public void StartRun()
    {
        Fill();
        foreach (var mission in save.Missions)
            if (mission.Goal is Goal.Distance or Goal.Combo) mission.Progress = 0;
    }

    public void Add(Goal goal, int amount = 1) => Update(goal, m => m.Progress + amount);

    public void Reach(Goal goal, int value) => Update(goal, m => Math.Max(m.Progress, value));

    private void Update(Goal goal, Func<Mission, int> next)
    {
        for (var i = 0; i < save.Missions.Count; i++)
        {
            var mission = save.Missions[i];
            if (mission.Goal != goal) continue;
            mission.Progress = Math.Min(mission.Target, next(mission));
            if (mission.Progress < mission.Target) continue;

            save.Candies += mission.Reward;
            save.MissionsCompleted++;
            save.Missions[i] = Create();
            Completed?.Invoke(mission);
        }
    }

    private Mission Create()
    {
        var options = Templates.Where(t => save.Missions.All(m => m.Goal != t.Goal)).ToArray();
        var template = options[random.Next(options.Length)];
        var tier = Math.Min(save.MissionsCompleted / 3, 8);
        return new Mission
        {
            Goal = template.Goal,
            Target = template.Target + template.Step * tier,
            Reward = template.Reward + 10 * tier
        };
    }
}
