import 'dart:convert';
import 'dart:io';
import 'package:http/http.dart' as http;
import 'package:testuser/config.dart';

class UploadService {
  Future<String?> uploadFile(File file, String jwtToken) async {
    // Ensure full URL with scheme (http:// or https://)
    final uri = Uri.parse("${AppConfig.ip.startsWith('http') ? AppConfig.ip : 'http://${AppConfig.ip}'}/api/upload/file");

    var request = http.MultipartRequest('POST', uri)
      ..headers['Authorization'] = 'Bearer $jwtToken'
      ..files.add(await http.MultipartFile.fromPath('file', file.path));

    try {
      final response = await request.send();

      if (response.statusCode == 200) {
        final resString = await response.stream.bytesToString();
        final data = json.decode(resString);
        return data['url']; // Return relative or full URL from backend
      } else {
        print("Upload failed [${response.statusCode}]: ${response.reasonPhrase}");
        return null;
      }
    } catch (e) {
      print("Upload exception: $e");
      return null;
    }
  }
}
