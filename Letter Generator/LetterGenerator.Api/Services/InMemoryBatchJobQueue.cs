using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace LetterGenerator.Api.Services
{
    public class InMemoryBatchJobQueue : IBatchJobQueue
    {
        private readonly Channel<BatchJobWorkItem> _queue;

        public InMemoryBatchJobQueue()
        {
            var options = new BoundedChannelOptions(capacity: 100)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            };

            _queue = Channel.CreateBounded<BatchJobWorkItem>(options);
        }

        public ValueTask EnqueueAsync(BatchJobWorkItem workItem)
        {
            return _queue.Writer.WriteAsync(workItem);
        }

        public ValueTask<BatchJobWorkItem> DequeueAsync(CancellationToken cancellationToken)
        {
            return _queue.Reader.ReadAsync(cancellationToken);
        }
    }
}
