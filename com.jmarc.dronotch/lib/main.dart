import 'package:flutter/material.dart';

void main() => runApp(const DroneotchApp());

class DroneotchApp extends StatelessWidget {
  const DroneotchApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Droneotch',
      theme: ThemeData(
        primarySwatch: Colors.blueGrey,
        scaffoldBackgroundColor: const Color(FF1E1F22),
      ),
      home: const NotchesPage(),
    );
  }
}

class NotchesPage extends StatelessWidget {
  const NotchesPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Droneotch'),
        backgroundColor: Colors.blueGrey,
      ),
      body: const Center(
        child: Text(
          'Droneotch - Notch Desktop Companion',
          style: TextStyle(color: Colors.white70, fontSize: 18),
        ),
      ),
    );
  }
}