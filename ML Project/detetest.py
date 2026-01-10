import torch
import cv2
import numpy as np
import requests
from groundingdino.util.inference import Model
from transformers import AutoProcessor

# المتغيرات العالمية
model = None
processor = None

def init_model():
    global model, processor
    if model is None or processor is None:
        print("🚀 Loading model...")
        processor = AutoProcessor.from_pretrained("IDEA-Research/grounding-dino-base")
        model = Model(
            model_config_path=r"E:\G_project\machine\ML Project\models\GroundingDINO\groundingdino\config\GroundingDINO_SwinB_cfg.py",
            model_checkpoint_path=r"E:\G_project\machine\ML Project\models\GroundingDINO\groundingdino\config\groundingdino_swinb_cogcoor.pth",
            device="cpu"
        )
        model.model.to("cpu")

def load_image_from_path_or_url(path_or_url):
    if path_or_url.startswith("http://") or path_or_url.startswith("https://"):
        response = requests.get(path_or_url)
        if response.status_code != 200:
            raise Exception(f"❌ Failed to load image from URL: {path_or_url}")
        image_array = np.asarray(bytearray(response.content), dtype=np.uint8)
        image = cv2.imdecode(image_array, cv2.IMREAD_COLOR)
    else:
        image = cv2.imread(path_or_url)

    if image is None:
        raise Exception(f"❌ Failed to decode image from path/url: {path_or_url}")
    return image

def merge_boxes(boxes):
    if boxes is None or len(boxes) == 0:
        return None
    x1 = np.min(boxes[:, 0])
    y1 = np.min(boxes[:, 1])
    x2 = np.max(boxes[:, 2])
    y2 = np.max(boxes[:, 3])
    return np.array([[x1, y1, x2, y2]])

def detect_merged_box(image_path, text_prompt, threshold=0.5):
    init_model()  # ✅ تحميل النموذج فقط عند الحاجة
    image = load_image_from_path_or_url(image_path)
    image = cv2.cvtColor(image, cv2.COLOR_BGR2RGB)

    output = model.predict_with_caption(
        image=image,
        caption=text_prompt,
        box_threshold=threshold,
        text_threshold=0.5
    )
    detections, phrases = output

    if detections.xyxy is None or len(detections.xyxy) == 0:
        return None, None

    boxes = np.array(detections.xyxy)
    merged_box = merge_boxes(boxes)

    return merged_box.tolist(), phrases
