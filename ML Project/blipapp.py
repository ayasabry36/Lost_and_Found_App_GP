# blipapp.py

from flask import Flask, request, jsonify
from PIL import Image
import requests
from io import BytesIO

# استيراد الدالة من ملف الموديل
from BLIP2Model import compare_caption_with_description

app = Flask(__name__)

@app.route("/process", methods=["POST"])
def process_item():
    try:
        data = request.get_json()
        print("Received data:", data)

        image_url = data.get("PhotoUrl")
        description = data.get("FinalDescription")
        item_id = data.get("ItemId")
        user_id = data.get("UserId")

        if not image_url or not description:
            return jsonify({"error": "Missing image_url or description"}), 400

        # تحميل الصورة من الرابط
        response = requests.get(image_url)
        image = Image.open(BytesIO(response.content))

        # استخدام الدالة للمقارنة
        result = compare_caption_with_description(image, description)

        # إضافة معلومات العنصر واليوزر
        result["ItemId"] = item_id
        result["UserId"] = user_id

        print("🔁 Result to return:", result)
        return jsonify(result)

    except Exception as e:
        return jsonify({"error": str(e)}), 500
@app.route("/batch_process", methods=["POST"])
def batch_process():
    try:
        data = request.get_json()
        print("📦 Received batch data:", data)

        status = data.get("Status", "").lower()
        image_url = data.get("PhotoUrl")
        candidates = data.get("Candidates")
        item_id = data.get("ItemId")
        user_id = data.get("UserId")
        main_description = data.get("FinalDescription")  # مهم جدًا لو Lost

        if not candidates:
            return jsonify({"error": "Missing candidates"}), 400

        results = []

        if status == "found":
            if not image_url:
                return jsonify({"error": "Missing image for found item"}), 400

            response = requests.get(image_url)
            image = Image.open(BytesIO(response.content))

            for candidate in candidates:
                desc = candidate.get("FinalDescription")
                compared_user_id = candidate.get("UserId")
                compared_item_id = candidate.get("ItemId")

                if not desc:
                    continue

                result = compare_caption_with_description(image, desc)
                result["ComparedDescription"] = desc
                result["ComparedUserId"] = compared_user_id
                result["ComparedItemId"] = compared_item_id

                print("📊 Result (found):", result)
                results.append(result)

        elif status == "lost":
            if not main_description:
                return jsonify({"error": "Missing description for lost item"}), 400

            for candidate in candidates:
                photo_url = candidate.get("PhotoUrl")
                compared_user_id = candidate.get("UserId")
                compared_item_id = candidate.get("ItemId")

                if not photo_url:
                    continue  # تجاهل العناصر اللي مفيهاش صور

                response = requests.get(photo_url)
                image = Image.open(BytesIO(response.content))

                result = compare_caption_with_description(image, main_description)
                result["ComparedUserId"] = compared_user_id
                result["ComparedItemId"] = compared_item_id
                result["ComparedImageUrl"] = photo_url

                print("📊 Result (lost):", result)
                results.append(result)

        else:
            return jsonify({"error": f"Unknown status: {status}"}), 400

        print(f"✅ Total results generated: {len(results)}")

        return jsonify({
            "ItemId": item_id,
            "UserId": user_id,
            "Results": results
        })

    except Exception as e:
        print("❌ Error occurred:", str(e))
        return jsonify({"error": str(e)}), 500




if __name__ == "__main__":
    app.run(host="0.0.0.0", port=5051, debug=True)

