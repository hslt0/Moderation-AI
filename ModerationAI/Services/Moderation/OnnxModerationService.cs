using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;

namespace ModerationAI.Services.Moderation;

public class OnnxModerationService : IDisposable, IModerationService
{
    private readonly InferenceSession _session;
    private readonly Tokenizer _tokenizer;
    private const int SequenceLength = 128;

    private readonly List<string> _labels =
    [
        "toxicity", "severe_toxicity", "obscene",
        "threat", "insult", "identity_hate"
    ];

    public OnnxModerationService()
    {
        // Adjust paths as necessary for your project structure
        var baseDir = AppContext.BaseDirectory;
        var modelPath = Path.Combine(baseDir, "Resources", "AI", "Bert", "model_quantized.onnx");
        var vocabPath = Path.Combine(baseDir, "Resources", "AI", "Bert", "vocab.txt");

        _session = new InferenceSession(modelPath);
        _tokenizer = BertTokenizer.Create(vocabPath);
    }

    public Dictionary<string, float> AnalyzeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new Dictionary<string, float>();

        // Tokenize and pad/truncate
        var encoded = _tokenizer.EncodeToIds(text);
        var tokenList = encoded.Select(t => (long)t).ToList();
            
        // Add CLS (101) and SEP (102) tokens if needed
        if (tokenList.Count == 0 || tokenList[0] != 101) tokenList.Insert(0, 101);
        if (tokenList.Last() != 102) tokenList.Add(102);

        var inputIds = new long[SequenceLength];
        var attentionMask = new long[SequenceLength];
        var tokenTypeIds = new long[SequenceLength];

        Array.Fill(inputIds, 0L);
        Array.Fill(attentionMask, 0L);
        Array.Fill(tokenTypeIds, 0L);

        var length = Math.Min(tokenList.Count, SequenceLength);
        for (var i = 0; i < length; i++)
        {
            inputIds[i] = tokenList[i];
            attentionMask[i] = 1L; // Mask valid tokens
        }
    
        var dimensions = new[] { 1, SequenceLength };

        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", new DenseTensor<long>(inputIds, dimensions)),
            NamedOnnxValue.CreateFromTensor("attention_mask", new DenseTensor<long>(attentionMask, dimensions)),
            NamedOnnxValue.CreateFromTensor("token_type_ids", new DenseTensor<long>(tokenTypeIds, dimensions))
        };

        using var results = _session.Run(inputs);
        var logits = results.First().AsTensor<float>().ToArray();

        var resultMap = new Dictionary<string, float>();
        var limit = Math.Min(_labels.Count, logits.Length);

        for (var i = 0; i < limit; i++)
        {
            resultMap[_labels[i]] = Sigmoid(logits[i]);
        }

        return resultMap;
    }
        
    public bool IsClean(string text, float threshold = 0.7f)
    {
        var analysis = AnalyzeText(text);

        return _labels.All(l
            => !analysis.ContainsKey(l)
               || !(analysis[l] > threshold));
    }

    private float Sigmoid(float x) => 1.0f / (1.0f + (float)Math.Exp(-x));

    public void Dispose() => _session.Dispose();
}