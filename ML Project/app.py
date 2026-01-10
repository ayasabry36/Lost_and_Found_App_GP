from flask import Flask, request, jsonify
from similarity_model import compare_all, compare_descriptions


app = Flask(__name__)

@app.route('/compare', methods=['POST'])
def compare():
    data = request.get_json()
    lost_items = data.get("lost_items", [])
    found_items = data.get("found_items", [])

    results = compare_all(lost_items, found_items)
    return jsonify({'results': results})

@app.route('/compare-description', methods=['POST'])
def compare_descs():
    data = request.get_json()
    lost_items = data.get("lost_items", [])
    found_items = data.get("found_items", [])

    results = compare_descriptions(lost_items, found_items)
    return jsonify({'results': results})

if __name__ == '__main__':
    app.run(debug=True, host="0.0.0.0", port=5002)
