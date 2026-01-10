from flask import Flask, request, jsonify
from similarity_model import compare_all

app = Flask(__name__)

@app.route('/compare', methods=['POST'])
def compare_json():
    data = request.get_json()
    lost_items = data.get('lost_items', [])
    found_items = data.get('found_items', [])

    if not lost_items or not found_items:
        return jsonify({'error': 'Please provide both lost_items and found_items'}), 400

    results = compare_all(lost_items, found_items)

    return jsonify({'results': results})


if __name__ == '__main__':
    app.run(debug=True, host="0.0.0.0", port=5001)
