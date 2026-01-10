from sentence_transformers import SentenceTransformer
from sklearn.metrics.pairwise import cosine_similarity

# تحميل نموذج SBERT
model = SentenceTransformer('paraphrase-MiniLM-L6-v2')

# دالة لحساب تشابه النصوص باستخدام SBERT
def text_similarity(text1, text2):
    if not text1 or not text2:
        return 0  # إذا كان الوصف مفقودًا
    embeddings = model.encode([text1, text2])
    return cosine_similarity([embeddings[0]], [embeddings[1]])[0][0]

# دالة لحساب تشابه الأرقام (خصائص مثل اللون والفئة)
def number_similarity(num1, num2):
    return 1 - abs(num1 - num2) / max(num1, num2) if max(num1, num2) != 0 else 1

# مقارنة عنصر lost مع found
def compare_single(lost, found):
    desc_sim = text_similarity(lost.get('description'), found.get('description'))
    location_sim = text_similarity(lost.get('location'), found.get('location'))

    color_sim = number_similarity(int(lost['color']), int(found['color']))
    subcat_sim = text_similarity(lost.get('subcategory'), found.get('subcategory'))
    cat_sim = text_similarity(lost.get('category'), found.get('category'))
    subsubcat_sim = text_similarity(lost.get('subsubcategory'), found.get('subsubcategory'))

    total = (desc_sim + location_sim + color_sim + subcat_sim + cat_sim + subsubcat_sim) / 6
    return round(total, 3)

# مقارنة جميع العناصر مع بعض
def compare_all(lost_items, found_items):
    results = []
    for lost in lost_items:
        for found in found_items:
            # استثناء العناصر التي تنتمي لنفس المستخدم
            if lost['user_id'] == found['user_id']:
                continue

            similarity = compare_single(lost, found)
            results.append({
                'lost_user': lost['user_id'],
                'lost_item_id': lost['item_id'],
                'found_user': found['user_id'],
                'found_item_id': found['item_id'],
                'matching': similarity
            })
    return results
