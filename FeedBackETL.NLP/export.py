from optimum.onnxruntime import ORTModelForSequenceClassification
from transformers import AutoTokenizer

model_id = "cardiffnlp/twitter-xlm-roberta-base-sentiment"

print("Descargando y convirtiendo el modelo a ONNX. Por favor espera...")
# export=True fuerza la conversión a ONNX al vuelo
model = ORTModelForSequenceClassification.from_pretrained(model_id, export=True)

# Agregamos use_fast=False para evadir el bug interno de transformers
tokenizer = AutoTokenizer.from_pretrained(model_id, use_fast=False)

print("Guardando archivos en la carpeta XML-RoBERTa...")
model.save_pretrained("./XML-RoBERTa")
tokenizer.save_pretrained("./XML-RoBERTa")
print("¡Proceso completado exitosamente!")