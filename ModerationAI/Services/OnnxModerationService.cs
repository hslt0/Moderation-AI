using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;
using ModerationAI.Services;

namespace ModerationAI.Services
{
    // Реалізація інтерфейсу IModerationService з використанням SentencePieceTokenizer
    public class OnnxModerationService : IModerationService, IDisposable
    {
        private readonly InferenceSession _session;
        private readonly Tokenizer _tokenizer;
        private const int SequenceLength = 128;

        // Лейбли моделі Detoxify (порядок важливий!)
        private readonly string[] _labels =
        [
            "toxicity", "severe_toxicity", "obscene", "identity_attack", 
            "insult", "threat", "sexual_explicit", "male", "female", 
            "homosexual_gay_or_lesbian", "christian", "jewish", 
            "muslim", "black", "white", "psychiatric_or_mental_illness"
        ];

        public OnnxModerationService()
        {
            var baseDir = AppContext.BaseDirectory;
            var onnxPath = Path.Combine(baseDir, "Models", "model.quant.onnx");
            var spModelPath = Path.Combine(baseDir, "Models", "sentencepiece.bpe.model");

            // 1. Перевірка файлів
            if (!File.Exists(onnxPath)) throw new FileNotFoundException($"ONNX Model missing: {onnxPath}");
            if (!File.Exists(spModelPath)) throw new FileNotFoundException($"SentencePiece model missing: {spModelPath}");

            // 2. Завантаження ONNX сесії
            try
            {
                _session = new InferenceSession(onnxPath);
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to load ONNX model: {ex.Message}");
            }

            // 3. Створення токенайзера через потік (Stream)
            try
            {
                // Відкриваємо файл як потік для читання
                using var stream = File.OpenRead(spModelPath);
                
                // Використовуємо знайдений вами метод Create
                // addBeginOfSentence: true, addEndOfSentence: true - стандарт для BERT-подібних моделей
                _tokenizer = SentencePieceTokenizer.Create(
                    modelStream: stream, 
                    addBeginningOfSentence: true, 
                    addEndOfSentence: true 
                );
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to create SentencePieceTokenizer: {ex.Message}");
            }
        }

        public Dictionary<string, float> AnalyzeText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new Dictionary<string, float>();

            // 1. Токенізація
            var encoding = _tokenizer.EncodeToIds(text);
            var inputIdsList = encoding.Select(x => (long)x).ToList();

            // 2. Padding (Підготовка масиву)
            long[] inputIds = new long[SequenceLength];
            long[] attentionMask = new long[SequenceLength];

            // Заповнюємо одиницями (1 = <pad>), щоб хвіст був правильним
            Array.Fill(inputIds, 1L); 
            Array.Fill(attentionMask, 0L);

            var length = Math.Min(inputIdsList.Count, SequenceLength);
            for (var i = 0; i < length; i++)
            {
                inputIds[i] = inputIdsList[i];
                attentionMask[i] = 1; 
            }

            // !!! ГОЛОВНИЙ ФІКС ТУТ !!!
            // Якщо перший токен це 1 (pad), міняємо його на 0 (start).
            // Це змусить модель "побачити" початок фрази.
            if (inputIds[0] == 1) 
            {
                inputIds[0] = 0;
            }

            // --- DEBUG: Перевір, тепер має бути [0, 67152, ..., 2, 1, 1...] ---
            Console.WriteLine($"[DEBUG] FINAL INPUT: [{string.Join(", ", inputIds.Take(10))}]");
    
            // 3. Створення тензорів
            var inputIdsTensor = new DenseTensor<long>(inputIds, new[] { 1, SequenceLength });
            var maskTensor = new DenseTensor<long>(attentionMask, new[] { 1, SequenceLength });

            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input_ids", inputIdsTensor),
                NamedOnnxValue.CreateFromTensor("attention_mask", maskTensor)
            };

            // 4. Запуск
            using var results = _session.Run(inputs);
            var logits = results.First().AsTensor<float>().ToArray();

            // 5. Результат
            var resultMap = new Dictionary<string, float>();
            var limit = Math.Min(_labels.Length, logits.Length);

            for (var i = 0; i < limit; i++)
            {
                resultMap[_labels[i]] = Sigmoid(logits[i]);
            }

            return resultMap;
        }

        public bool IsClean(string text, float threshold = 0.2f)
        {
            var analysis = AnalyzeText(text);
            
            // Перевіряємо тільки категорії порушень
            var toxicCategories = new[] { "toxicity", "severe_toxicity", "obscene", "identity_attack", "insult", "threat", "sexual_explicit" };

            foreach (var category in toxicCategories)
            {
                // Якщо хоча б одна категорія перевищує поріг (наприклад 0.7) - текст поганий
                if (analysis.ContainsKey(category) && analysis[category] > threshold)
                    return false; 
            }
            return true;
        }

        private float Sigmoid(float x) => 1.0f / (1.0f + (float)Math.Exp(-x));

        public void Dispose()
        {
            _session?.Dispose();
        }
    }
}