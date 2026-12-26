const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || "http://127.0.0.1:8080/api";
const API_ORIGIN = API_BASE_URL.replace(/\/api\/?$/, "");

export function resolveAvatarUrl(rawUrl) {
  const raw = rawUrl?.trim();
  if (!raw) return "";

  if (raw.startsWith("http://") || raw.startsWith("https://")) {
    return raw;
  }

  return `${API_ORIGIN}${raw}`;
}

export function formatSubscriptionDate(value) {
  if (!value) return "—";

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return "—";

  return date.toLocaleDateString("ru-RU");
}

export function mapFollowerItem(item) {
  const userName = item.followerUserName || "user";

  return {
    key: item.subscriptionId ?? item.followerProfileId,
    profileId: item.followerProfileId,
    userName,
    avatarUrl: resolveAvatarUrl(item.followerAvatarUrl),
    meta: `Подписан с ${formatSubscriptionDate(item.subscribedAt)}`,
  };
}

export function mapFollowingItem(item) {
  const userName = item.followingUserName || "user";

  return {
    key: item.subscriptionId ?? item.followingProfileId,
    profileId: item.followingProfileId,
    userName,
    avatarUrl: resolveAvatarUrl(item.followingAvatarUrl),
    meta: `Подписка с ${formatSubscriptionDate(item.subscribedAt)}`,
  };
}

export function getInitials(userName) {
  return (userName || "U").slice(0, 2).toUpperCase();
}
