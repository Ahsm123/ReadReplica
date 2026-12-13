using System;
using System.Threading.Tasks;

namespace ReadReplica
{
    // Sammenligner (id, version) med leaderen og henter det, replicaen mangler.
    // Bruger samme Apply som events, så det er ligegyldigt, om en række kommer
    // herfra eller fra linket, og hvor mange gange.
    //
    // Simpel sammenligning pr. blogpost.
    public static class AntiEntropy
    {
        public static async Task Sync(LeaderState leader, TombstoneReplica replica, Guid postId)
        {
            if (leader.Latest.TryGetValue(postId, out BlogEvent latest))
            {
                long? version = await replica.GetVersion(postId);
                if (version == null || version < latest.Version)
                {
                    await replica.Apply(latest);
                }
            }
            else
            {
                // Leaderen har hard-deletet. Replicaen kan se, at rækken mangler,
                // men kender ikke versionen af sletningen og kan ikke lave en tombstone.
                await replica.HardDelete(postId);
            }
        }
    }
}
