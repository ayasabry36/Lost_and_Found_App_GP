from transformers import BlipProcessor, BlipForConditionalGeneration
from PIL import Image
import torch
from sentence_transformers import SentenceTransformer, util

# تحميل معالج BLIP والنموذج
blip_path = r"E:\G_project\machine\ML Project\models\blip-image-captioning-base"
processor = BlipProcessor.from_pretrained(blip_path)
model = BlipForConditionalGeneration.from_pretrained(blip_path)

# تحميل موديل Sentence-BERT
sbert_model = SentenceTransformer('all-MiniLM-L6-v2')

# عتبة التشابه
threshold = 0.35

def compare_caption_with_description(image_path_or_pil, description, threshold_override=None):
    """
    يقارن بين وصف مكتوب ووصف يتم توليده من صورة باستخدام BLIP و Sentence-BERT.
    """
    try:
        image = image_path_or_pil
        if isinstance(image_path_or_pil, str):
            image = Image.open(image_path_or_pil).convert("RGB")
        else:
            image = image_path_or_pil.convert("RGB")

        inputs = processor(images=image, return_tensors="pt")
        with torch.no_grad():
            out = model.generate(**inputs, num_beams=3, max_length=50)
            generated = processor.decode(out[0], skip_special_tokens=True)

        used_threshold = threshold_override if threshold_override is not None else threshold
        embeddings = sbert_model.encode([description, generated], convert_to_tensor=True)
        similarity = util.pytorch_cos_sim(embeddings[0], embeddings[1]).item()

        match_status = "matched" if similarity >= used_threshold else "not_matched"

        return {
            "GeneratedCaption": generated,
            "SimilarityScore": similarity,
            "MatchStatus": match_status
        }

    except Exception as e:
        return {"error": str(e)}
