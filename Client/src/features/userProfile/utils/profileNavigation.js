export function getProfileRoute(profileId, currentProfileId) {
  const id = Number(profileId);
  if (!Number.isInteger(id) || id <= 0) {
    return null;
  }

  if (currentProfileId != null && id === Number(currentProfileId)) {
    return { name: "myProfile" };
  }

  return { name: "userProfile", params: { profileId: id } };
}
