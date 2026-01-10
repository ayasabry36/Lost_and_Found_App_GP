 import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import 'dart:io';
import 'package:testuser/update_profile_screen.dart';
import 'package:testuser/config.dart';



class UserProfileScreen extends StatefulWidget {
  const UserProfileScreen({super.key});

  @override
  _UserProfileScreenState createState() => _UserProfileScreenState();
}

class _UserProfileScreenState extends State<UserProfileScreen> {

  
  late String baseUri;

  @override
  void initState() {
    super.initState();
    setBaseUri(); // Initialize baseUri
  }






Future<void> deleteAccount(String token) async {
  final response = await http.delete(
    Uri.parse("http://192.168.43.64:5000/Auth/profile"), // Adjust endpoint as needed
    headers: {
      'Content-Type': 'application/json',
      'Authorization': 'Bearer $token',
    },
  );

  if (response.statusCode == 200) {
    // Successfully deleted account
    SharedPreferences prefs = await SharedPreferences.getInstance();
    await prefs.remove('token'); // Clear token

    // Show success message
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text("Account deleted successfully!"),
        backgroundColor: Colors.green,  // Optional: Change color for success
      ),
    );

    // Navigate to login screen
    Navigator.pushReplacementNamed(context, "/login"); // Navigate to login screen
  } else {
    // Handle failure
    print("Failed to delete account: ${response.body}");
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text("Failed to delete account")),
    );
  }
}




  void setBaseUri() {
    if (Platform.isAndroid) {
      baseUri = "${AppConfig.ip}/Auth/profile";
    } else if (Platform.isIOS) {
      baseUri = "${AppConfig.ip}/Auth/profile";
    } else {
      baseUri = "http://localhost:5000/Auth/profile";
    }
  }

  Future<Map<String, dynamic>> getUserProfile(String token) async {
    try {
      final response = await http.get(
        Uri.parse(baseUri), // Use baseUri directly
        headers: {
          'Content-Type': 'application/json',
          'Authorization': 'Bearer $token',
        },
      );

      print('Response Status: ${response.statusCode}');
      print('Response Body: ${response.body}');

      if (response.statusCode == 200) {
        return {'success': true, 'data': json.decode(response.body)};
      } else {
        return {
          'success': false,
          'message': json.decode(response.body)['message'] ?? 'Fetch failed'
        };
      }
    } catch (e) {
      print('Error: $e');
      return {'success': false, 'message': 'Error: $e'};
    }
  }

  Future<String> getToken() async {
    SharedPreferences prefs = await SharedPreferences.getInstance();
    return prefs.getString('token') ?? '';
  }

 @override
Widget build(BuildContext context) {
  return Scaffold(
    appBar: AppBar(
      title: Text(
        'PROFILE',
        style: TextStyle(
            color: Colors.black, fontSize: 23, fontWeight: FontWeight.bold),
      ),
    ),
    body: FutureBuilder<String>(
      future: getToken(),
      builder: (context, tokenSnapshot) {
        if (tokenSnapshot.connectionState == ConnectionState.waiting) {
          return Center(child: CircularProgressIndicator());
        }

        if (!tokenSnapshot.hasData || tokenSnapshot.data!.isEmpty) {
          return Center(
            child: Text('No token found. Please log in first.'),
          );
        }

        String token = tokenSnapshot.data!;

        return FutureBuilder<Map<String, dynamic>>(
          future: getUserProfile(token),
          builder: (context, snapshot) {
            if (snapshot.connectionState == ConnectionState.waiting) {
              return Center(child: CircularProgressIndicator());
            }

            if (!snapshot.hasData || !snapshot.data!['success']) {
              return Center(
                child: Text(
                  snapshot.data?['message'] ?? 'Error fetching user data',
                  style: TextStyle(color: Colors.red, fontSize: 16),
                ),
              );
            }

            var user = snapshot.data!['data'];

            return Padding(
              padding: const EdgeInsets.all(16.0),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  SizedBox(height: 20),
                  Padding(
                    padding: const EdgeInsets.all(16.0),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        userInfoRow(Icons.person, user['name'] ?? 'N/A'),
                        divider(),
                        userInfoRow(Icons.email, user['email'] ?? 'N/A'),
                        divider(),
                        userInfoRow(Icons.phone, user['phone'] ?? 'N/A'),
                      ],
                    ),
                  ),
                  SizedBox(height: 20),
                  actionButton(Icons.edit, 'Edit Profile', () {
                    Navigator.push(
                      context,
                      MaterialPageRoute(
                        builder: (context) => UpdateProfilePage(
                          name: user['name'] ?? '',
                          email: user['email'] ?? '',
                          phone: user['phone'] ?? '',
                        ),
                      ),
                    ).then((_) => setState(() {}));
                  }),
                  SizedBox(height: 20),
                  actionButton(Icons.delete, 'Delete Account', () async {
                    String token = await getToken();
                    await deleteAccount(token);
                  }),
                  SizedBox(height: 20),
                  actionButton(Icons.logout, 'Log Out', () {}),
                ],
              ),
            );
          },
        );
      },
    ),
  );
}

Widget userInfoRow(IconData icon, String text) {
  return Row(
    children: [
      Container(
        padding: EdgeInsets.all(8),
        decoration: BoxDecoration(
          color: Color.fromARGB(255, 72, 16, 61),
          shape: BoxShape.circle,
        ),
        child: Icon(icon, color: Colors.white),
      ),
      SizedBox(width: 10),
      Text(
        text,
        style: TextStyle(fontSize: 18, fontWeight: FontWeight.normal),
      ),
    ],
  );
}

Widget divider() {
  return Padding(
    padding: EdgeInsets.symmetric(vertical: 10),
    child: Divider(thickness: 1.5, color: Colors.grey[400]),
  );
}

Widget actionButton(IconData icon, String text, VoidCallback onPressed) {
  return ElevatedButton.icon(
    onPressed: onPressed,
    icon: Icon(icon, color: Colors.white),
    label: Text(
      text,
      style: TextStyle(color: Colors.white, fontSize: 18),
    ),
    style: ElevatedButton.styleFrom(
      backgroundColor: Color.fromARGB(255, 72, 16, 61),
      minimumSize: Size(double.infinity, 60),
      padding: EdgeInsets.symmetric(vertical: 18),
    ),
  );
}

}