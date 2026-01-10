import 'package:flutter/material.dart';

class ChatScreen extends StatelessWidget {


  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text("Chat"),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () => Navigator.pop(context), // يرجع للصفحة السابقة
        ),
      ),
      body: const Center(child: Text("No chats available.")),
    );
  }
}
