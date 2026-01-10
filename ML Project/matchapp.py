from flask import Flask, request, jsonify
from matcher import compute_similarity

app = Flask(__name__)

@app.route("/match", methods=["POST"])
def match_items():
    data = request.get_json()
    print("==== RECEIVED DATA ====")
    print(data)

    lost_items = data.get("lostItems", [])
    found_items = data.get("foundItems", [])
    threshold = data.get("threshold", 0.3)

    results = []

    for lost in lost_items:
        for found in found_items:
            if lost["itemId"] == found["itemId"] or lost["userId"] == found["userId"]:
                continue

            sim = compute_similarity(
                lost["imagePath"],
                [lost["boxX1"], lost["boxY1"], lost["boxX2"], lost["boxY2"]],
                found["imagePath"],
                [found["boxX1"], found["boxY1"], found["boxX2"], found["boxY2"]]
            )

            print(f"Similarity between L{lost['itemId']} and F{found['itemId']}: {sim}")

            if sim is None:
                continue

            if sim >= threshold:
                results.append({
                    "lost_item_id": lost["itemId"],
                    "found_item_id": found["itemId"],
                    "lost_user_id": lost["userId"],
                    "found_user_id": found["userId"],
                    "similarity": float(sim)  # ← fix here
                })

    return jsonify({
        "match_count": len(results),
        "matches": results
    })

if __name__ == "__main__":
    app.run(debug=True, port=5004)
