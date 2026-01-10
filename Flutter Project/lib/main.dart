import 'dart:io';
import 'package:flutter/material.dart';
import 'package:testuser/l_page.dart';
import 'package:testuser/notifications_screen.dart';
import 'package:testuser/Screens/chat_screen.dart';
import 'package:testuser/map_page.dart'; // ✅ صفحة الخريطة
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:permission_handler/permission_handler.dart';
import 'package:timezone/data/latest.dart' as tz;

void main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await _initializeNotifications();
  runApp(const MainApp());
}

Future<void> _initializeNotifications() async {
  tz.initializeTimeZones();

  const AndroidInitializationSettings androidSettings =
      AndroidInitializationSettings('@mipmap/ic_launcher');

  const InitializationSettings settings =
      InitializationSettings(android: androidSettings);

  final plugin = FlutterLocalNotificationsPlugin();
  await plugin.initialize(settings);

  if (Platform.isAndroid) {
    final status = await Permission.notification.status;
    if (!status.isGranted) {
      await Permission.notification.request();
    }
  }
}

class MainApp extends StatelessWidget {
  const MainApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      debugShowCheckedModeBanner: false,
      initialRoute: '/',
      routes: {
        '/': (context) => const HomePage(),
        '/login': (context) => const LoginPage(),
        '/notifications': (context) => NotificationsScreen(),
        '/chat': (context) => const ChatRouteHandler(),
        '/map': (context) => MapPage(), // ✅ صفحة الخريطة
      },
    );
  }
}

class ChatRouteHandler extends StatelessWidget {
  const ChatRouteHandler({super.key});

  @override
  Widget build(BuildContext context) {
    final args =
        ModalRoute.of(context)!.settings.arguments as Map<String, dynamic>;

    final String userId = args['userId'].toString();
    final String jwtToken = args['token']?.toString() ?? '';
    final String currentUserId = args['currentUserId'].toString();

    return ChatScreen(
      currentUserId: currentUserId,
      otherUserId: userId,
      jwtToken: jwtToken,
    );
  }
}

class HomePage extends StatelessWidget {
  const HomePage({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: const Color.fromARGB(255, 72, 16, 61),
      body: Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Text(
              "LOST & FOUND",
              style: TextStyle(
                fontSize: 40,
                fontWeight: FontWeight.bold,
                color: Colors.white,
              ),
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 70),
            Image.asset(
              "assets/images/lf2.png",
              width: 300,
              height: 300,
              fit: BoxFit.cover,
            ),
            const SizedBox(height: 90),
            GestureDetector(
              onTap: () {
                Navigator.pushNamed(context, '/login'); // ✅ route name
              },
              child: const Text(
                "Get Start ",
                style: TextStyle(
                  color: Colors.white,
                  fontSize: 25,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
