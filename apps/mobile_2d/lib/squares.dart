import 'location_service.dart';

/// One rounded square of the world (0.001 degrees, roughly 110 m by 50 m here).
/// It is derived from a [RoundedPosition], so it carries no finer location.
class SquareId {
  const SquareId(this.latCell, this.lonCell);

  factory SquareId.of(RoundedPosition position) =>
      SquareId((position.lat * 1000).round(), (position.lon * 1000).round());

  final int latCell;
  final int lonCell;

  SquareId shifted(int dLat, int dLon) =>
      SquareId(latCell + dLat, lonCell + dLon);

  @override
  bool operator ==(Object other) =>
      other is SquareId && other.latCell == latCell && other.lonCell == lonCell;

  @override
  int get hashCode => Object.hash(latCell, lonCell);
}

/// The squares around [center], as rows from north (first) to south (last),
/// each row from west to east. The row and column count is `radius * 2 + 1`.
List<List<SquareId>> visibleSquares(SquareId center, int radius) => [
  for (var dLat = radius; dLat >= -radius; dLat--)
    [for (var dLon = -radius; dLon <= radius; dLon++) center.shifted(dLat, dLon)],
];
