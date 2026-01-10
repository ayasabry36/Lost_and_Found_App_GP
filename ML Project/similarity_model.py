from flask import Flask, request, jsonify
from datetime import datetime
from math import radians, sin, cos, sqrt, atan2
from sentence_transformers import SentenceTransformer, util

app = Flask(__name__)

# ================================
# 🔸 تحميل موديل SBERT
model = SentenceTransformer('paraphrase-MiniLM-L6-v2')

# 🔸 تشابه الأوصاف
def description_similarity(desc1, desc2):
    if not desc1 or not desc2:
        return 0.0
    emb1 = model.encode(desc1, convert_to_tensor=True)
    emb2 = model.encode(desc2, convert_to_tensor=True)
    return util.cos_sim(emb1, emb2).item()

# ================================
# 🔸 تشابه الوقت
def time_similarity(lost, found):
    if not lost.get("lost_start_datetime") or not lost.get("lost_end_datetime") or not found.get("found_datetime"):
        return 0.0

    try:
        lost_start = datetime.fromisoformat(lost["lost_start_datetime"])
        lost_end = datetime.fromisoformat(lost["lost_end_datetime"])
        found_time = datetime.fromisoformat(found["found_datetime"])

        if found_time < lost_start:
            return 0.0

        delta_from_start = (found_time - lost_start).days
        if delta_from_start > 15:
            return 0.0

        if lost_start <= found_time <= lost_end:
            return 1.0

        delta_days = (found_time - lost_end).total_seconds() / (60 * 60 * 24)

        if delta_days <= 1:
            return 0.9
        elif delta_days <= 3:
            return 0.7
        elif delta_days <= 5:
            return 0.5
        elif delta_days <= 7:
            return 0.3
        elif delta_days <= 10:
            return 0.2
        else:
            return 0.0

    except Exception as e:
        print("⛔ Error parsing date:", e)
        return 0.0

# ================================
# 🔸 مسافة haversine
def haversine_distance(lat1, lon1, lat2, lon2):
    R = 6371
    dlat = radians(lat2 - lat1)
    dlon = radians(lon2 - lon1)

    a = sin(dlat / 2) ** 2 + cos(radians(lat1)) * cos(radians(lat2)) * sin(dlon / 2) ** 2
    c = 2 * atan2(sqrt(a), sqrt(1 - a))
    return R * c

# 🔸 تشابه الماركرز
def markers_similarity(lost_markers, found_markers):
    if not lost_markers or not found_markers:
        return 0

    best = 0
    for lost_marker in lost_markers:
        for found_marker in found_markers:
            lat1 = lost_marker.get("latitude") or lost_marker.get("Latitude")
            lon1 = lost_marker.get("longitude") or lost_marker.get("Longitude")
            lat2 = found_marker.get("latitude") or found_marker.get("Latitude")
            lon2 = found_marker.get("longitude") or found_marker.get("Longitude")

            if None in (lat1, lon1, lat2, lon2):
                continue

            distance = haversine_distance(lat1, lon1, lat2, lon2)

            if distance < 0.2:
                best = max(best, 1.0)
            elif distance < 1:
                best = max(best, 0.8)
            elif distance < 5:
                best = max(best, 0.6)
            elif distance < 10:
                best = max(best, 0.4)
            elif distance < 20:
                best = max(best, 0.2)

    return best

# ================================
# 🔸 مقارنة الوقت والموقع
def compare_all(lost_items, found_items):
    results = []
    for lost in lost_items:
        for found in found_items:
            if lost['user_id'] == found['user_id']:
                continue

            time_sim = time_similarity(lost, found)
            loc_sim = markers_similarity(lost.get("markers"), found.get("markers"))

            results.append({
                'lost_user': lost['user_id'],
                'lost_item_id': lost['item_id'],
                'found_user': found['user_id'],
                'found_item_id': found['item_id'],
                'time_similarity': round(time_sim, 3),
                'location_similarity': round(loc_sim, 3)
            })

    return results

# ================================
# 🔸 مقارنة الأوصاف فقط
def compare_descriptions(lost_items, found_items):
    results = []
    for lost in lost_items:
        for found in found_items:
            if lost.get("user_id") == found.get("user_id"):
                continue

            score = description_similarity(
                lost.get("description", ""), found.get("description", "")
            )
            results.append({
                "lost_user": lost["user_id"],
                "lost_item_id": lost["item_id"],
                "found_user": found["user_id"],
                "found_item_id": found["item_id"],
                "description_similarity": round(score, 3)
            })
    return results