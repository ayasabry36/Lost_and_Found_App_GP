import torch
import cv2
import numpy as np
import matplotlib.pyplot as plt
from groundingdino.util.inference import Model
from transformers import AutoProcessor

# تحميل النموذج والمعالج
def load_model():
    processor = AutoProcessor.from_pretrained("IDEA-Research/grounding-dino-base")
    model = Model(
        model_config_path="config/GroundingDINO_SwinB_cfg.py",
        model_checkpoint_path="weights/groundingdino_swinb_cogcoor.pth",
        device="cpu"
    )
    return processor, model

# اكتشاف العناصر من صورة
def detect(image_path, prompt, processor, model, box_threshold=0.4, text_threshold=0.3):
    image = cv2.imread(image_path)
    image_rgb = cv2.cvtColor(image, cv2.COLOR_BGR2RGB)

    detections, phrases = model.predict_with_caption(
        image=image_rgb,
        caption=prompt,
        box_threshold=box_threshold,
        text_threshold=text_threshold
    )

    if detections.xyxy is None or len(detections.xyxy) == 0:
        print("❌ لا يوجد عناصر مطابقة.")
        return image_rgb

    boxes = np.array(detections.xyxy)
    for box in boxes:
        x1, y1, x2, y2 = map(int, box)
        cv2.rectangle(image_rgb, (x1, y1), (x2, y2), (0, 255, 0), 2)

    return image_rgb

# عرض الصورة
def show(image):
    plt.imshow(image)
    plt.axis("off")
    plt.show()

# ======= التجربة =======
if __name__ == "__main__":
    processor, model = load_model()
    image_path = "test_images/laptop.jpg"
    prompt = "A small cat"
    result = detect(image_path, prompt, processor, model)
    show(result)
