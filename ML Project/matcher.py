# matcher.py
import cv2
import numpy as np
import torch
import torchvision.transforms as transforms
from torchvision.models import resnet50
from sklearn.metrics.pairwise import cosine_similarity
import os
import requests
from io import BytesIO
from PIL import Image

# Setup model
device = "cuda" if torch.cuda.is_available() else "cpu"
model = resnet50(pretrained=True)
model.fc = torch.nn.Identity()
model.eval().to(device)

# Preprocessing
transform = transforms.Compose([
    transforms.ToPILImage(),
    transforms.Resize((224, 224)),
    transforms.ToTensor(),
    transforms.Normalize(mean=[0.485, 0.456, 0.406],
                         std=[0.229, 0.224, 0.225])
])

# Load and crop image
def load_and_crop(img_path, box):
    try:
        if img_path.startswith("http"):
            response = requests.get(img_path)
            img = Image.open(BytesIO(response.content)).convert("RGB")
            img = np.array(img)
        else:
            if not os.path.exists(img_path):
                raise FileNotFoundError(f"Image not found: {img_path}")
            img = cv2.imread(img_path)
            img = cv2.cvtColor(img, cv2.COLOR_BGR2RGB)

        x1, y1, x2, y2 = map(int, box)
        return img[y1:y2, x1:x2]
    except Exception as e:
        print(f"Cropping error: {e}")
        return None

# Extract features
def extract_features(img):
    with torch.no_grad():
        input_tensor = transform(img).unsqueeze(0).to(device)
        features = model(input_tensor).cpu().numpy().flatten()
    return features

# Compute similarity
def compute_similarity(img_path1, box1, img_path2, box2):
    try:
        crop1 = load_and_crop(img_path1, box1)
        crop2 = load_and_crop(img_path2, box2)
    except Exception as e:
        print(f"Cropping error: {e}")
        return None

    features1 = extract_features(crop1)
    features2 = extract_features(crop2)
    similarity = cosine_similarity([features1], [features2])[0][0]
    return round(similarity, 4)
