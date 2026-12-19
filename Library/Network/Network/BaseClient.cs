using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Network
{
    public class BaseClient<TTag> : IClient<TTag>
        where TTag : unmanaged, Enum
    {
        private List<IProtocol<TTag>> protocols = new List<IProtocol<TTag>>();
        private List<IMessageModule<TTag>> modules = new List<IMessageModule<TTag>>();
        private List<Request<TTag>> requests = new List<Request<TTag>>();
        protected List<IProtocol<TTag>> Protocols => protocols;
        protected List<IMessageModule<TTag>> Modules => modules;
        protected List<Request<TTag>> Requests => requests;

        public void AddRequest(IProtocol<TTag> protocol, TTag tag, Action<IReader> response,
            int timeoutMilliseconds = 0, Action<Exception> onError = null)
        {
            var request = new Request<TTag>(protocol, tag, response, onError);
            lock (requests)
            {
                requests.Add(request);
            }
            _ = CheckTimeout(request, timeoutMilliseconds);
        }

        private async Task CheckTimeout(Request<TTag> request, int timeoutMilliseconds)
        {
            if (timeoutMilliseconds > 0)
            {
                await Task.Delay(timeoutMilliseconds);
                var isTimeout = false;

                lock (requests)
                {
                    isTimeout = requests.Remove(request);
                }

                if (isTimeout)
                {
                    OnTimeout(request);
                    var exception = new TimeoutException();
                    request.Throw(exception);
                }
            }
        }

        public virtual bool ValidatePacketSize(int size)
        {
            return size >= 0 && size <= 10 * 1024 * 1024;
        }

        protected virtual void OnTimeout(Request<TTag> request)
        {
        }

        protected virtual void OnConnected(IProtocol<TTag> protocol)
        {
        }

        void IClient<TTag>.OnConnected(IProtocol<TTag> protocol)
        {
            OnConnected(protocol);
        }

        protected virtual void OnDisconnected(IProtocol<TTag> protocol)
        {
        }

        void IClient<TTag>.OnDisconnected(IProtocol<TTag> protocol)
        {
            IMessageModule<TTag>[] currentModules;
            lock (modules)
            {
                currentModules = modules.ToArray();
            }

            foreach (var module in currentModules)
            {
                module.OnDisconnect(protocol);
            }

            OnDisconnected(protocol);
        }

        protected virtual void OnError(IProtocol<TTag> protocol, Exception ex)
        {
        }

        void IClient<TTag>.OnError(IProtocol<TTag> protocol, Exception ex)
        {
            OnError(protocol, ex);
        }

        protected virtual void HandleMessage(Message<TTag> message)
        {
        }

        void IClient<TTag>.OnMessage(Message<TTag> message)
        {
            List<Request<TTag>> invokedRequests = null;
            lock (requests)
            {
                for (int i = requests.Count - 1; i >= 0; i--)
                {
                    var request = requests[i];
                    if (ReferenceEquals(message.Protocol, request.Protocol) &&
                        EqualityComparer<TTag>.Default.Equals(message.Tag, request.Tag))
                    {
                        requests.RemoveAt(i);
                        if (invokedRequests == null) invokedRequests = new List<Request<TTag>>();
                        invokedRequests.Add(request);
                    }
                }
            }

            if (invokedRequests != null)
            {
                for (int i = 0; i < invokedRequests.Count; i++)
                {
                    var reader = message.Reader;
                    invokedRequests[i].Invoke(reader);
                    reader.Reset();
                }
            }

            IMessageModule<TTag>[] currentModules;
            lock (modules)
            {
                currentModules = modules.ToArray();
            }

            foreach (var module in currentModules)
            {
                module.HandleMessage(message);
                message.Reader.Reset();
            }

            HandleMessage(message);
        }

        public void AddProtocol(IProtocol<TTag> protocol)
        {
            lock (protocols)
            {
                protocols.Add(protocol);
            }

            protocol.OnAddTo(this);
        }

        public void RemoveProtocol(IProtocol<TTag> protocol)
        {
            lock (protocols)
            {
                protocols.Remove(protocol);
            }

            protocol.OnRemove(this);
        }

        public TP GetProtocol<TP>() where TP : IProtocol<TTag>
        {
            lock (protocols)
            {
                foreach (var protocol in protocols)
                {
                    if (protocol is TP p)
                    {
                        return p;
                    }
                }
            }

            return default(TP);
        }

        public void RemoveProtocol<TP>() where TP : IProtocol<TTag>
        {
            IProtocol<TTag> removedProtocol = null;
            lock (protocols)
            {
                for (int i = 0; i < protocols.Count; i++)
                {
                    var protocol = protocols[i];
                    if (protocol is TP)
                    {
                        removedProtocol = protocol;
                        protocols.RemoveAt(i);
                        break;
                    }
                }
            }

            removedProtocol?.OnRemove(this);
        }

        public void TransferProtocol(IProtocol<TTag> protocol, BaseClient<TTag> targetClient)
        {
            if (targetClient == this || targetClient == null) return;
            bool removed = false;
            lock (protocols)
            {
                removed = protocols.Remove(protocol);
            }

            if (removed)
            {
                protocol.OnRemove(this);
                targetClient.AddProtocol(protocol);
            }
        }

        public void TransferProtocol<TP>(BaseClient<TTag> targetClient) where TP : IProtocol<TTag>
        {
            if (targetClient == this || targetClient == null) return;

            IProtocol<TTag> removedProtocol = null;
            lock (protocols)
            {
                for (int i = 0; i < protocols.Count; i++)
                {
                    var protocol = protocols[i];
                    if (protocol is TP)
                    {
                        removedProtocol = protocol;
                        protocols.RemoveAt(i);
                        break;
                    }
                }
            }

            if (removedProtocol != null)
            {
                removedProtocol.OnRemove(this);
                targetClient.AddProtocol(removedProtocol);
            }
        }

        public void AddModule(IMessageModule<TTag> module)
        {
            lock (modules)
            {
                modules.Add(module);
            }

            module.OnAddTo(this);
        }

        public void RemoveModule(IMessageModule<TTag> module)
        {
            lock (modules)
            {
                modules.Remove(module);
            }

            module.OnRemove(this);
        }

        public void RemoveModule<TM>() where TM : IMessageModule<TTag>
        {
            IMessageModule<TTag> removedModule = null;
            lock (modules)
            {
                for (int i = 0; i < modules.Count; i++)
                {
                    var module = modules[i];
                    if (module is TM)
                    {
                        removedModule = module;
                        modules.RemoveAt(i);
                        break;
                    }
                }
            }

            removedModule?.OnRemove(this);
        }

        public TM GetModule<TM>() where TM : IMessageModule<TTag>
        {
            lock (modules)
            {
                for (int i = 0; i < modules.Count; i++)
                {
                    var module = modules[i];
                    if (module is TM m)
                    {
                        return m;
                    }
                }
            }

            return default(TM);
        }
    }
}
