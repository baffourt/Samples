using System.Threading;
using System.Threading.Tasks;

namespace LetterGenerator.Api.Services
{
    public interface IBatchJobQueue
    {
        ValueTask EnqueueAsync(BatchJobWorkItem workItem);
        ValueTask<BatchJobWorkItem> DequeueAsync(CancellationToken cancellationToken);
    }
}
