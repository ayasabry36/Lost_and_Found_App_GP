import 'package:flutter/material.dart';
import 'package:testuser/api_login.dart';
import 'home_screen.dart';
import 'package:testuser/R_page.dart';
import 'forgotpass_page.dart';
import 'dart:convert';
import 'dart:math';
import 'dart:io';
import 'package:http/io_client.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:timezone/data/latest.dart' as tz;
import 'package:timezone/timezone.dart' as tz;
import 'package:testuser/config.dart';

class LoginPage extends StatefulWidget {
  const LoginPage({super.key});

  @override
  _LoginPageState createState() => _LoginPageState();
}

class _LoginPageState extends State<LoginPage> {
  final _formKey = GlobalKey<FormState>();
  final TextEditingController emailController = TextEditingController();
  final TextEditingController passwordController = TextEditingController();
  bool isLoading = false;
  bool _obscurePassword = true;

  final ApiHandler apiHandler = ApiHandler();

  Future<void> showUnseenNotificationsForLoggedUser() async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('token');

    if (token == null) return;

    final client = HttpClient();
    client.badCertificateCallback = (_, __, ___) => true;
    final ioClient = IOClient(client);

    final baseUri = Platform.isAndroid || Platform.isIOS
        ? "${AppConfig.ip}/api/notifications"
        : "http://localhost:5000/api/notifications";

    try {
      final response = await ioClient.get(
        Uri.parse(baseUri),
        headers: {"Authorization": "Bearer $token"},
      );

      if (response.statusCode == 200) {
        final data = (json.decode(response.body)['\$values'] ?? []) as List;

        final filtered = data
            .map((e) => Map<String, dynamic>.from(e))
            .where((n) => n['isShown'] != true)
            .toList();

        final plugin = FlutterLocalNotificationsPlugin();

        for (var n in filtered) {
          final int id = (n['notificationId'] is int &&
                  n['notificationId'] <= 2147483647)
              ? n['notificationId']
              : Random().nextInt(2147483647);

          await plugin.show(
            id,
            '🔔 Notification',
            n['message'] ?? 'New message',
            const NotificationDetails(
              android: AndroidNotificationDetails(
                'match_channel',
                'Match Notifications',
                importance: Importance.high,
                priority: Priority.high,
                showWhen: true,
              ),
            ),
          );
        }
      }
    } catch (e) {
      debugPrint('❌ Error showing notifications: $e');
    }
  }

  String? extractUserIdFromToken(String token) {
    try {
      final parts = token.split('.');
      if (parts.length != 3) return null;

      final payload = base64.normalize(parts[1]);
      final decoded = utf8.decode(base64Url.decode(payload));
      final payloadMap = json.decode(decoded);

      return payloadMap["sub"] ??
          payloadMap["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"];
    } catch (e) {
      print("❌ Failed to decode token: $e");
      return null;
    }
  }

  Future<void> login() async {
    if (!_formKey.currentState!.validate()) return;

    setState(() => isLoading = true);

    LoginRequest loginRequest = LoginRequest(
      email: emailController.text.trim(),
      password: passwordController.text.trim(),
    );

    final response = await apiHandler.loginUser(loginRequest);

    setState(() => isLoading = false);

    if (response['success']) {
      var token = response['data']?['token'] ?? response['data']?['data']?['token'];
      if (token != null) {
        final prefs = await SharedPreferences.getInstance();
        await prefs.setString('token', token);

        final userId = extractUserIdFromToken(token);
        if (userId != null) {
          await prefs.setString('userId', userId);
          print("✅ User ID saved: $userId");
        }

        print("✅ Token saved");
        await showUnseenNotificationsForLoggedUser();

        Navigator.pushReplacement(
          context,
          MaterialPageRoute(builder: (context) => HomeScreen()),
        );
      } else {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Token missing in response'), backgroundColor: Colors.red),
        );
      }
    } else {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(response['message'] ?? 'Login failed'),
          backgroundColor: Colors.red,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.white,
      body: SingleChildScrollView(
        child: Column(
          children: [
            Stack(
              children: [
                ClipPath(
                  clipper: CustomShapeClipper(),
                  child: Container(
                    height: 230,
                    color: const Color.fromARGB(255, 72, 16, 61),
                  ),
                ),
                Positioned(
                  top: 50,
                  left: 20,
                  child: IconButton(
                    icon: Icon(Icons.arrow_back, color: Colors.white),
                    onPressed: () => Navigator.pop(context),
                  ),
                ),
                Positioned(
                  top: 40,
                  left: MediaQuery.of(context).size.width / 2 - 50,
                  child: Text(
                    "SIGN IN",
                    style: TextStyle(
                      color: Colors.white,
                      fontSize: 30,
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                ),
              ],
            ),
            SizedBox(height: 10),
            Padding(
              padding: const EdgeInsets.all(16.0),
              child: Form(
                key: _formKey,
                child: Column(
                  children: [
                    TextFormField(
                      controller: emailController,
                      decoration: InputDecoration(
                        labelText: 'Email',
                        border: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(10),
                        ),
                        prefixIcon: Icon(Icons.email_outlined),
                      ),
                      keyboardType: TextInputType.emailAddress,
                      validator: (value) {
                        if (value == null || value.isEmpty) return 'Email is required';
                        if (!RegExp(r'^[^@]+@[^@]+\.[^@]+').hasMatch(value)) return 'Enter a valid email';
                        return null;
                      },
                    ),
                    SizedBox(height: 20),
                    TextFormField(
                      controller: passwordController,
                      decoration: InputDecoration(
                        labelText: 'Password',
                        border: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(10),
                        ),
                        prefixIcon: Icon(Icons.lock_outlined),
                        suffixIcon: IconButton(
                          icon: Icon(_obscurePassword ? Icons.visibility_off : Icons.visibility),
                          onPressed: () => setState(() => _obscurePassword = !_obscurePassword),
                        ),
                      ),
                      obscureText: _obscurePassword,
                      validator: (value) {
                        if (value == null || value.isEmpty) return 'Password is required';
                        if (value.length < 6) return 'Password must be at least 6 characters';
                        return null;
                      },
                    ),
                    SizedBox(height: 10),
                    GestureDetector(
                      onTap: () => Navigator.push(
                        context,
                        MaterialPageRoute(builder: (context) => ForgotPasswordPage()),
                      ),
                      child: Text(
                        "Forgot your password?",
                        style: TextStyle(
                          color: const Color.fromARGB(255, 89, 16, 74),
                          fontSize: 16,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                    SizedBox(height: 30),
                    isLoading
                        ? CircularProgressIndicator()
                        : ElevatedButton(
                            onPressed: login,
                            style: ElevatedButton.styleFrom(
                              backgroundColor: const Color.fromARGB(255, 72, 16, 61),
                              padding: EdgeInsets.symmetric(horizontal: 120, vertical: 20),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(15),
                              ),
                            ),
                            child: Text("SIGN IN", style: TextStyle(fontSize: 18, color: Colors.white)),
                          ),
                    SizedBox(height: 20),
                    GestureDetector(
                      onTap: () => Navigator.push(
                        context,
                        MaterialPageRoute(builder: (context) => RegisterPage()),
                      ),
                      child: Text(
                        "Don't have an account? Sign up",
                        style: TextStyle(
                          color: const Color.fromARGB(255, 89, 16, 74),
                          fontSize: 16,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class CustomShapeClipper extends CustomClipper<Path> {
  @override
  Path getClip(Size size) {
    Path path = Path();
    path.lineTo(0, size.height - 100);
    path.quadraticBezierTo(
        size.width / 4, size.height - 50, size.width / 2, size.height - 100);
    path.quadraticBezierTo(
        3 * size.width / 4, size.height - 150, size.width, size.height - 100);
    path.lineTo(size.width, 0);
    path.close();
    return path;
  }

  @override
  bool shouldReclip(CustomClipper<Path> oldClipper) => false;
}
