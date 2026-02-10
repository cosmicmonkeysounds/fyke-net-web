import { Vector2, Vector3 } from 'three';

export function lerp(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

export function clamp(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, value));
}

export function randomRange(min: number, max: number): number {
  return Math.random() * (max - min) + min;
}

export function distance2D(a: Vector3, b: Vector3): number {
  const dx = a.x - b.x;
  const dy = a.y - b.y;
  return Math.sqrt(dx * dx + dy * dy);
}

export function moveToward(current: number, target: number, maxDelta: number): number {
  if (Math.abs(target - current) <= maxDelta) {
    return target;
  }
  return current + Math.sign(target - current) * maxDelta;
}

export function moveToward2D(current: Vector2, target: Vector2, maxDelta: number): Vector2 {
  const diff = new Vector2(target.x - current.x, target.y - current.y);
  const dist = diff.length();
  if (dist <= maxDelta || dist === 0) {
    return target.clone();
  }
  diff.normalize().multiplyScalar(maxDelta);
  return new Vector2(current.x + diff.x, current.y + diff.y);
}

export function moveToward3D(current: Vector3, target: Vector3, maxDelta: number): Vector3 {
  const diff = new Vector3(target.x - current.x, target.y - current.y, target.z - current.z);
  const dist = diff.length();
  if (dist <= maxDelta || dist === 0) {
    return target.clone();
  }
  diff.normalize().multiplyScalar(maxDelta);
  return new Vector3(current.x + diff.x, current.y + diff.y, current.z + diff.z);
}

export function perpendicular2D(direction: Vector2): Vector2 {
  return new Vector2(-direction.y, direction.x).normalize();
}
