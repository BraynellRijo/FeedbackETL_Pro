using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;

public class SentimentAnalyzer
{
    private const string MODEL_PATH = "C:\\Users\\rijob\\Documents\\C-5\\Electiva 1\\ETL_Project\\FeedBackETL.NLP\\XML-RoBERTa\\model.onnxModels/cardiffnlp-twitter-xlm-roberta-base-sentiment.onnx";
    private const string TOKENIZER_PATH = "C:\\Users\\rijob\\Documents\\C-5\\Electiva 1\\ETL_Project\\FeedBackETL.NLP\\XML-RoBERTa\\sentencepiece.bpe.model";
    private readonly InferenceSession _session;
    private readonly Tokenizer _tokenizer;

    public SentimentAnalyzer()
    {
        // Cargar el modelo ONNX en memoria
        _session = new InferenceSession(MODEL_PATH);

        // Cargar el modelo de SentencePiece usando un FileStream
        // IMPORTANTE: tokenizerPath debe apuntar al archivo "sentencepiece.bpe.model", NO al .json
        using var stream = File.OpenRead(TOKENIZER_PATH);

        // Le indicamos que agregue los tokens de inicio (<s>) y fin (</s>) que XLM-RoBERTa exige
        _tokenizer = SentencePieceTokenizer.Create(stream, addBeginningOfSentence:true, addEndOfSentence: true);
    }

    public (string Sentiment, int Rating) PredictSentiment(string comment)
    {
        // Tokenizar el texto (Obtener solo los IDs numéricos de las palabras)
        IReadOnlyList<int> encodedIds = _tokenizer.EncodeToIds(comment);

        // ONNX para XLM-R requiere arrays de tipo Int64 (long)
        long[] ids = encodedIds.Select(id => (long)id).ToArray();

        // Crear el attention_mask: Como procesamos 1 solo comentario, todas las palabras reciben atención (1)
        long[] mask = Enumerable.Repeat(1L, ids.Length).ToArray();

        int sequenceLength = ids.Length;

        // Las matrices bidimensionales: 1 fila (batch_size = 1) y X columnas (sequence_length)
        var inputIdsTensor = new DenseTensor<long>(ids, new[] { 1, sequenceLength });
        var attentionMaskTensor = new DenseTensor<long>(mask, new[] { 1, sequenceLength });

        // Preparar las entradas con los nombres exactos que exige el modelo ONNX
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", inputIdsTensor),
            NamedOnnxValue.CreateFromTensor("attention_mask", attentionMaskTensor)
        };

        // Ejecutar la inferencia
        using IDisposableReadOnlyCollection<DisposableNamedOnnxValue> results = _session.Run(inputs);

        // Obtener los resultados (logits) de la red neuronal
        var outputTensor = results.First().AsTensor<float>();
        float[] logits = outputTensor.ToArray();

        // Interpretar los resultados
        return DecodeResults(logits);
    }

    private (string Sentiment, int Rating) DecodeResults(float[] logits)
    {
        // Encontrar la clase dominante (Sentimiento clásico)
        float maxLogit = logits.Max();
        int maxIndex = Array.IndexOf(logits, maxLogit);

        string sentiment = maxIndex switch
        {
            0 => "Negativo",
            1 => "Neutro",
            2 => "Positivo",
            _ => "Desconocido"
        };

        // Función Softmax: Convierte los logits en porcentajes (0 a 1)
        float[] exps = logits.Select(x => (float)Math.Exp(x - maxLogit)).ToArray();
        float sumExp = exps.Sum();
        float[] probs = exps.Select(x => x / sumExp).ToArray();

        // Promedio ponderado para escalar a 1-5 estrellas
        // probs[0]=Negativo(1), probs[1]=Neutro(3), probs[2]=Positivo(5)
        float score = (probs[0] * 1.0f) + (probs[1] * 3.0f) + (probs[2] * 5.0f);

        // Asegurar el límite matemático y redondear al número entero más cercano
        int rating = (int)Math.Round(Math.Clamp(score, 1.0f, 5.0f));

        return (sentiment, rating);
    }
}