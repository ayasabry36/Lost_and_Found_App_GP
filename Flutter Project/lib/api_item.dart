import 'dart:convert';
import 'dart:io';
import 'package:http/io_client.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:testuser/config.dart';

class ApiItem {
  static const String baseUri = "${AppConfig.ip}/api/items";

  /// 📌 إضافة عنصر جديد إلى الـ API
  static Future<Map<String, dynamic>?> addItem({
    required String description, // سيتم إرساله إلى customDescription
    String? photoUrl,
    required String location,
    required String status,
    String? color,
    int? categoryId,
    int? subCategoryId,
    int? subSubCategoryId,
    DateTime? foundDateTime,
    DateTime? lostStartDateTime,
    DateTime? lostEndDateTime,
  }) async {
    try {
      SharedPreferences prefs = await SharedPreferences.getInstance();
      String? token = prefs.getString('token');

      if (token == null) return null;

      final Map<String, dynamic> itemData = {
        "description": "", // نتركه فارغ لأننا سنستخدم customDescription
        "customDescription": description.trim(), // الوصف يذهب هنا
        "photoURL":
            (photoUrl?.trim().isEmpty ?? true) ? null : photoUrl!.trim(),
        "location": location.trim(),
        "status": status,
        "color": color,
        "uploadDate": DateTime.now().toUtc().toIso8601String(),
      };

      // إضافة الحقول الاختيارية فقط إذا كانت موجودة
      if (categoryId != null) itemData["categoryId"] = categoryId;
      if (subCategoryId != null) itemData["subCategoryId"] = subCategoryId;
      if (subSubCategoryId != null)
        itemData["subSubCategoryId"] = subSubCategoryId;

      if (foundDateTime != null) {
        itemData["FoundDateTime"] = foundDateTime.toUtc().toIso8601String();
      }
      if (lostStartDateTime != null) {
        itemData["LostStartDateTime"] =
            lostStartDateTime.toUtc().toIso8601String();
      }
      if (lostEndDateTime != null) {
        itemData["LostEndDateTime"] = lostEndDateTime.toUtc().toIso8601String();
      }

      final httpClient = _createHttpClient();
      final response = await httpClient.post(
        Uri.parse(baseUri),
        headers: {
          "Content-Type": "application/json",
          "Authorization": "Bearer $token",
        },
        body: jsonEncode(itemData),
      );

      if (response.statusCode == 201) {
        return jsonDecode(response.body);
      } else {
        print("Failed to add item: ${response.statusCode} - ${response.body}");
        return null;
      }
    } catch (e) {
      print("Error adding item: $e");
      return null;
    }
  }

  /// 📌 تحديث عنصر موجود
  static Future<Map<String, dynamic>?> updateItem({
    required int itemId,
    required String description, // سيتم إرساله إلى customDescription
    String? photoUrl,
    required String location,
    required String status,
    String? color,
    int? categoryId,
    int? subCategoryId,
    int? subSubCategoryId,
    DateTime? foundDateTime,
    DateTime? lostStartDateTime,
    DateTime? lostEndDateTime,
  }) async {
    try {
      SharedPreferences prefs = await SharedPreferences.getInstance();
      String? token = prefs.getString('token');

      if (token == null) return null;

      final Map<String, dynamic> itemData = {
        "description": "", // نتركه فارغ لأننا سنستخدم customDescription
        "customDescription": description.trim(), // الوصف يذهب هنا
        "photoURL":
            (photoUrl?.trim().isEmpty ?? true) ? null : photoUrl!.trim(),
        "location": location.trim(),
        "status": status,
        "color": color,
      };

      // إضافة الحقول الاختيارية فقط إذا كانت موجودة
      if (categoryId != null) itemData["categoryId"] = categoryId;
      if (subCategoryId != null) itemData["subCategoryId"] = subCategoryId;
      if (subSubCategoryId != null)
        itemData["subSubCategoryId"] = subSubCategoryId;

      if (foundDateTime != null) {
        itemData["FoundDateTime"] = foundDateTime.toUtc().toIso8601String();
      }
      if (lostStartDateTime != null) {
        itemData["LostStartDateTime"] =
            lostStartDateTime.toUtc().toIso8601String();
      }
      if (lostEndDateTime != null) {
        itemData["LostEndDateTime"] = lostEndDateTime.toUtc().toIso8601String();
      }

      final httpClient = _createHttpClient();
      final response = await httpClient.put(
        Uri.parse("$baseUri/$itemId"),
        headers: {
          "Content-Type": "application/json",
          "Authorization": "Bearer $token",
        },
        body: jsonEncode(itemData),
      );

      if (response.statusCode == 200) {
        return jsonDecode(response.body);
      } else {
        print(
            "Failed to update item: ${response.statusCode} - ${response.body}");
        return null;
      }
    } catch (e) {
      print("Error updating item: $e");
      return null;
    }
  }

  /// 📌 جلب جميع العناصر الخاصة بالمستخدم مع عرض `Category` و `SubCategory`
  static Future<List<Map<String, dynamic>>?> fetchUserItems() async {
    try {
      SharedPreferences prefs = await SharedPreferences.getInstance();
      String? token = prefs.getString('token');

      if (token == null) return null;

      final httpClient = _createHttpClient();
      final response = await httpClient.get(
        Uri.parse(baseUri),
        headers: {"Authorization": "Bearer $token"},
      );

      if (response.statusCode == 200) {
        final List<dynamic> items = json.decode(response.body);
        return items.map((item) => item as Map<String, dynamic>).toList();
      } else {
        print(
            "Failed to fetch items: ${response.statusCode} - ${response.body}");
        return null;
      }
    } catch (e) {
      print("Error fetching items: $e");
      return null;
    }
  }

  /// 📌 جلب عنصر واحد بـ ID
  static Future<Map<String, dynamic>?> fetchItemById(int itemId) async {
    try {
      SharedPreferences prefs = await SharedPreferences.getInstance();
      String? token = prefs.getString('token');

      if (token == null) return null;

      final httpClient = _createHttpClient();
      final response = await httpClient.get(
        Uri.parse("$baseUri/$itemId"),
        headers: {"Authorization": "Bearer $token"},
      );

      if (response.statusCode == 200) {
        return jsonDecode(response.body);
      } else {
        print(
            "Failed to fetch item: ${response.statusCode} - ${response.body}");
        return null;
      }
    } catch (e) {
      print("Error fetching item: $e");
      return null;
    }
  }

  /// 📌 حذف عنصر
  static Future<bool> deleteItem(int itemId) async {
    try {
      SharedPreferences prefs = await SharedPreferences.getInstance();
      String? token = prefs.getString('token');

      if (token == null) return false;

      final httpClient = _createHttpClient();
      final response = await httpClient.delete(
        Uri.parse("$baseUri/$itemId"),
        headers: {"Authorization": "Bearer $token"},
      );

      if (response.statusCode == 200 || response.statusCode == 204) {
        return true;
      } else {
        print(
            "Failed to delete item: ${response.statusCode} - ${response.body}");
        return false;
      }
    } catch (e) {
      print("Error deleting item: $e");
      return false;
    }
  }

  /// 📌 البحث في العناصر
  static Future<List<Map<String, dynamic>>?> searchItems({
    String? searchQuery,
    String? status,
    String? color,
    int? categoryId,
    int? subCategoryId,
    int? subSubCategoryId,
  }) async {
    try {
      SharedPreferences prefs = await SharedPreferences.getInstance();
      String? token = prefs.getString('token');

      if (token == null) return null;

      // بناء query parameters
      Map<String, String> queryParams = {};
      if (searchQuery != null && searchQuery.trim().isNotEmpty) {
        queryParams['search'] = searchQuery.trim();
      }
      if (status != null) queryParams['status'] = status;
      if (color != null) queryParams['color'] = color;
      if (categoryId != null) queryParams['categoryId'] = categoryId.toString();
      if (subCategoryId != null)
        queryParams['subCategoryId'] = subCategoryId.toString();
      if (subSubCategoryId != null)
        queryParams['subSubCategoryId'] = subSubCategoryId.toString();

      final uri =
          Uri.parse("$baseUri/search").replace(queryParameters: queryParams);

      final httpClient = _createHttpClient();
      final response = await httpClient.get(
        uri,
        headers: {"Authorization": "Bearer $token"},
      );

      if (response.statusCode == 200) {
        final List<dynamic> items = json.decode(response.body);
        return items.map((item) => item as Map<String, dynamic>).toList();
      } else {
        print(
            "Failed to search items: ${response.statusCode} - ${response.body}");
        return null;
      }
    } catch (e) {
      print("Error searching items: $e");
      return null;
    }
  }

  /// 🔹 دالة لإنشاء `HttpClient` مع السماح بالشهادات غير الموثوقة
  static IOClient _createHttpClient() {
    final ioc = HttpClient();
    ioc.badCertificateCallback =
        (X509Certificate cert, String host, int port) => true;
    return IOClient(ioc);
  }
}
