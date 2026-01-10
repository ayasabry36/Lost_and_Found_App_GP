import 'package:signalr_core/signalr_core.dart';
import 'dart:io';
import 'package:testuser/config.dart';
import '../models/message_type.dart' as custom;

class ChatService {
  late HubConnection _hubConnection;
  final String jwtToken;
  final String userId;
  final String serverUrl;
  bool isConnected = false;

  ChatService({
    required this.jwtToken,
    required this.userId,
  }) : serverUrl = Platform.isAndroid || Platform.isIOS
          ? "${AppConfig.ip}/chatHub"
          : "http://localhost:5000/chatHub";

  Future<void> connect({
    required Function(
      String message,
      String fromUserId, {
      String? attachmentUrl,
      custom.MessageType? type,
      DateTime? timestamp,
      bool? isRead,
      bool? isDelivered,
    }) onMessageReceived,
  }) async {
    _hubConnection = HubConnectionBuilder()
        .withUrl(
          serverUrl,
          HttpConnectionOptions(
            accessTokenFactory: () async => jwtToken,
          ),
        )
        .build();
  
    _hubConnection.on('ReceiveMessage', (arguments) {
      if (arguments != null && arguments.length >= 2) {
        final message = arguments[0] as String;
        final fromUserId = arguments[1] as String;
        final attachmentUrl = arguments.length > 2 ? arguments[2] as String? : null;
        final type = arguments.length > 3 ? parseMessageType(arguments[3]) : custom.MessageType.text;
        final timestamp = arguments.length > 4 ? DateTime.tryParse(arguments[4]) : null;
        final isRead = arguments.length > 5 ? arguments[5] as bool? : null;
        final isDelivered = arguments.length > 6 ? arguments[6] as bool? : null;

        onMessageReceived(
          message,
          fromUserId,
          attachmentUrl: attachmentUrl,
          type: type,
          timestamp: timestamp,
          isRead: isRead,
          isDelivered: isDelivered,
        );
      }
    });

    await _hubConnection.start();
    isConnected = true;
  }

  Future<void> disconnect() async {
    if (isConnected) {
      await _hubConnection.stop();
      isConnected = false;
    }
  }

  Future<void> sendMessage({
    required String toUserId,
    required String message,
    String? attachmentUrl,
    custom.MessageType type = custom.MessageType.text,
  }) async {
    if (!isConnected) return;

    await _hubConnection.invoke('SendMessageToUser', args: [
      toUserId,
      message,
      attachmentUrl ?? '',
      type.index,
    ]);
  }

  Future<List<Map<String, dynamic>>> getChatHistory(String otherUserId) async {
    if (!isConnected) return [];

    final result = await _hubConnection.invoke('GetChatHistory', args: [otherUserId]);
    if (result is List) {
      return result.map<Map<String, dynamic>>((e) {
        return Map<String, dynamic>.from(e as Map);
      }).toList();
    }
    return [];
  }

  custom.MessageType parseMessageType(dynamic typeValue) {
    int typeIndex = typeValue is int ? typeValue : int.tryParse(typeValue.toString()) ?? 0;
    switch (typeIndex) {
      case 1:
        return custom.MessageType.image;
      case 2:
        return custom.MessageType.voice;
      default:
        return custom.MessageType.text;
    }
  }

  Future<Map<String, int>> getUnreadCounts(String userId) async {
    if (!isConnected) return {};

    final result = await _hubConnection.invoke('GetUnreadCounts', args: [userId]);
    if (result is Map) {
      return Map<String, int>.from(result.map((k, v) => MapEntry(k.toString(), int.tryParse(v.toString()) ?? 0)));
    }
    return {};
  }

Future<void> markMessagesAsRead(String fromUserId) async {
  if (!isConnected) return;

  try {
    await _hubConnection.invoke('MarkMessagesAsRead', args: [fromUserId]);
  } catch (e) {
    print("Error marking messages as read: $e");
  }
}

}
