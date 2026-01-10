from flask import Flask, request, jsonify
from detetest import detect_merged_box  # ✅ نفس الدالة بتاعة العنصر الواحد

app = Flask(__name__)

@app.route("/detect_multiple_boxes", methods=["POST"])
def detect_multiple_boxes():
    data = request.json
    items = data.get("items", [])

    print(f"📦 Received {len(items)} items for detection.")

    results = []

    for item in items:
        image_path = item.get("PhotoURL")
        text_prompt = item.get("FinalDescription")
        item_id = item.get("ItemId")
        user_id = item.get("UserId")

        # تخطي لو في بيانات ناقصة
        if not image_path or not text_prompt or item_id is None or user_id is None:
            print(f"⚠️ Skipping item {item_id} due to missing fields.")
            continue

        try:
            box, _ = detect_merged_box(image_path, text_prompt)

            result = {
                "itemId": item_id,
                "userId": user_id,
                "box": box if box else None
            }
            print("✅ Processed:", result)
            results.append(result)
        except Exception as e:
            print(f"❌ Error processing item {item_id}: {e}")
            continue

    return jsonify({"results": results})

if __name__ == "__main__":
    print("✅ Flask is starting...")
    app.run(port=5050, debug=True)

