using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using M28.Devices.Support;

namespace M28.Devices.Solutions
{
    /// <summary>
    /// What a SignalR hub does underneath: remember which connection is interested in which
    /// group ("line-3"), and push a message to everyone in a group. Screens stop asking
    /// "anything new?" every second; the server tells them.
    /// </summary>
    public sealed class LineHub
    {
        private readonly object _gate = new object();
        private readonly Dictionary<string, Dictionary<string, IClientConnection>> _groups =
            new Dictionary<string, Dictionary<string, IClientConnection>>();

        /// <summary>Given: how many connections are in a group right now.</summary>
        public int CountIn(string group)
        {
            lock (_gate)
            {
                Dictionary<string, IClientConnection> members;
                return _groups.TryGetValue(group, out members) ? members.Count : 0;
            }
        }

        // EXERCISE 6a: Put a connection into a group. Create the group's dictionary if this is
        // its first member. Joining twice is harmless (use the indexer, not Add). Inside lock (_gate).
        public void Join(IClientConnection client, string group)
        {
            lock (_gate)
            {
                Dictionary<string, IClientConnection> members;
                if (!_groups.TryGetValue(group, out members))
                {
                    members = new Dictionary<string, IClientConnection>();
                    _groups[group] = members;
                }

                members[client.Id] = client;
            }
        }

        // EXERCISE 6b: A connection is gone (tab closed, network lost). Remove it from EVERY group.
        // Unknown ids are fine. Inside lock (_gate).
        public void Disconnect(string connectionId)
        {
            lock (_gate)
            {
                foreach (var members in _groups.Values) members.Remove(connectionId);
            }
        }

        // EXERCISE 6c: Send the message to every connection in the group. Return how many received it.
        //   - Inside the lock, copy the group's members into a list. No such group -> return 0.
        //   - OUTSIDE the lock, start SendOrDropAsync for each of them, all at once, and await
        //     them together with Task.WhenAll. Count the 'true' results.
        public async Task<int> PublishAsync(string group, string message)
        {
            List<IClientConnection> targets;
            lock (_gate)
            {
                Dictionary<string, IClientConnection> members;
                if (!_groups.TryGetValue(group, out members)) return 0;
                targets = members.Values.ToList();
            }

            var sends = targets.Select(client => SendOrDropAsync(client, message));
            var results = await Task.WhenAll(sends).ConfigureAwait(false);
            return results.Count(delivered => delivered);
        }

        // EXERCISE 6d: Send to one connection. It worked -> true. It threw -> that connection is
        // dead: Disconnect it and return false. No exception leaves this method.
        private async Task<bool> SendOrDropAsync(IClientConnection client, string message)
        {
            try
            {
                await client.SendAsync(message).ConfigureAwait(false);
                return true;
            }
            catch (Exception)
            {
                Disconnect(client.Id);
                return false;
            }
        }
    }
}
