<template>
  <Teleport to="body">
    <div v-if="modelValue" class="modal-overlay" @click="close">
      <div class="modal-content" @click.stop>
        <button class="modal-close" @click="close">×</button>

        <div v-if="loading" class="modal-state">
          Загрузка поста...
        </div>

        <div v-else-if="error" class="modal-state modal-error">
          {{ error }}
        </div>

        <div v-else-if="post" class="details-layout">
          <article class="post-card">
            <div class="post-card-top">
              <h2 class="post-title">{{ post.title }}</h2>
              <ReportButton
                target-type="post"
                :target-id="post.id"
                :is-authenticated="isAuthenticated"
              />
            </div>
          
            <div class="post-meta">
              <RouterLink
                v-if="post.authorProfileId"
                class="author-link"
                :to="profileRoute(post.authorProfileId)"
                @click.stop
              >
                {{ post.authorName }}
              </RouterLink>
              <span v-else>{{ post.authorName }}</span>
              <span>•</span>
              <span>{{ formatDate(post.createdAt) }}</span>
            </div>
          
            <div v-if="post.tags?.length" class="post-tags">
              <span v-for="tag in post.tags" :key="tag.id" class="post-tag">
                {{ tag.name }}
              </span>
            </div>
          
            <div class="post-body">{{ post.content }}</div>

            <div class="post-actions-row">
              <ReactionBar
                :likes-count="post.likesCount ?? 0"
                :dislikes-count="post.dislikesCount ?? 0"
                :current-user-reaction="post.currentUserReaction"
                :is-authenticated="isAuthenticated"
                :pending="reactionPending"
                @set="setPostReaction"
                @remove="removePostReaction"
                @request-auth="openLoginModal"
              />

              <button
                type="button"
                class="post-comments-toggle"
                @click="commentsExpanded = !commentsExpanded"
              >
                <span class="post-comments-toggle-icon">💬</span>
                <span class="post-comments-toggle-text">
                  {{ commentsExpanded ? "Скрыть комментарии" : "Показать комментарии" }}
                </span>
                <span class="post-comments-toggle-count">
                  {{ post.commentCount ?? 0 }}
                </span>
              </button>
            </div>
          </article>
        
          <PostCommentsSection
            v-if="commentsExpanded"
            ref="commentsSection"
            class="comments-section"
            :post-id="post.id"
            :is-authenticated="isAuthenticated"
            :initial-count="post.commentCount ?? 0"
            :target-comment-id="targetCommentId"
          />
        </div>
      </div>
    </div>
  </Teleport>
</template>

<script setup>
import { ref, watch, onMounted, onBeforeUnmount } from "vue";
import { postService } from "@/features/post/api/postService";
import { reactionService } from "@/features/reactions/api/reactionService";
import { useModalStore } from "@/shared/stores/modalStore";
import { useProfileRoute } from "@/features/userProfile/composables/useProfileRoute";
import PostCommentsSection from "@/features/comments/components/PostCommentsSection.vue";
import ReactionBar from "@/shared/components/ReactionBar.vue";
import ReportButton from "@/features/reports/components/ReportButton.vue";

const props = defineProps({
  modelValue: { type: Boolean, default: false },
  postId: { type: Number, default: null },
  isAuthenticated: { type: Boolean, default: false },
  targetCommentId: { type: Number, default: null },
});

const emit = defineEmits(["update:modelValue", "reaction-updated"]);
const modalStore = useModalStore();
const { profileRoute } = useProfileRoute();

const loading = ref(false);
const error = ref("");
const post = ref(null);
const commentsExpanded = ref(false);
const commentsSection = ref(null);
const reactionPending = ref(false);
let refreshTimer = null;

const close = () => {
  post.value = null;
  error.value = "";
  loading.value = false;
  emit("update:modelValue", false);
};

function openLoginModal() {
  modalStore.openLoginModal();
}

function applyReactionResult(result) {
  if (!post.value) return;

  post.value = {
    ...post.value,
    likesCount: result.likesCount,
    dislikesCount: result.dislikesCount,
    currentUserReaction: result.currentUserReaction,
  };

  emit("reaction-updated", result);
}

async function setPostReaction(reactionType) {
  if (!post.value || reactionPending.value) return;

  reactionPending.value = true;
  try {
    const response = await reactionService.setPostReaction(post.value.id, reactionType);
    applyReactionResult(response.data);
  } finally {
    reactionPending.value = false;
  }
}

async function removePostReaction() {
  if (!post.value || reactionPending.value) return;

  reactionPending.value = true;
  try {
    const response = await reactionService.removePostReaction(post.value.id);
    applyReactionResult(response.data);
  } finally {
    reactionPending.value = false;
  }
}

const loadPost = async ({ silent = false } = {}) => {
  if (!props.modelValue || !props.postId) return;

  if (!silent) {
    loading.value = true;
    error.value = "";
    post.value = null;
  }

  try {
    const response = await postService.getPostById(props.postId);
    post.value = response.data;
    emit("reaction-updated", {
      entityId: response.data.id,
      likesCount: response.data.likesCount,
      dislikesCount: response.data.dislikesCount,
      currentUserReaction: response.data.currentUserReaction,
    });
  } catch (e) {
    if (!silent) {
      error.value = "Не удалось загрузить пост.";
    }
    console.error(e);
  } finally {
    if (!silent) {
      loading.value = false;
    }
  }
};

async function refreshOpenPost() {
  if (!props.modelValue || !props.postId || document.hidden) return;

  await loadPost({ silent: true });
  if (commentsExpanded.value) {
    await commentsSection.value?.refreshComments?.();
  }
}

function startRefreshTimer() {
  stopRefreshTimer();
  refreshTimer = window.setInterval(refreshOpenPost, 10000);
}

function stopRefreshTimer() {
  if (refreshTimer) {
    window.clearInterval(refreshTimer);
    refreshTimer = null;
  }
}

watch(
  () => [props.modelValue, props.postId],
  async ([isOpen, id]) => {
    if (!isOpen || !id) {
      post.value = null;
      error.value = "";
      loading.value = false;
      commentsExpanded.value = false;
      return;
    }

    commentsExpanded.value = !!props.targetCommentId;
    await loadPost();
    startRefreshTimer();
  },
  { immediate: true }
);

watch(
  () => props.modelValue,
  (isOpen) => {
    if (!isOpen) {
      stopRefreshTimer();
    }
  }
);

watch(
  () => props.targetCommentId,
  (commentId) => {
    if (commentId) {
      commentsExpanded.value = true;
    }
  }
);

watch(
  () => props.modelValue,
  (isOpen) => {
    if (isOpen) {
      const scrollBarWidth = window.innerWidth - document.documentElement.clientWidth;
      document.body.style.overflow = "hidden";
      document.body.style.paddingRight = `${scrollBarWidth}px`;
    } else {
      document.body.style.overflow = "";
      document.body.style.paddingRight = "";
    }
  },
  { immediate: true }
);

const onKeydown = (e) => {
  if (e.key === "Escape" && props.modelValue) {
    close();
  }
};

onMounted(() => {
  window.addEventListener("keydown", onKeydown);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", onKeydown);
  stopRefreshTimer();
  document.body.style.overflow = "";
  document.body.style.paddingRight = "";
});

const formatDate = (isoDate) => {
  if (!isoDate) return "";
  return new Date(isoDate).toLocaleString("ru-RU", {
    year: "numeric",
    month: "long",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
};
</script>

<style scoped>
.modal-overlay {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.55);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
  z-index: 1000;
}

.modal-content {
  position: relative;
  width: calc(100vw - 32px);
  max-width: 1040px;
  max-height: 92vh;
  overflow-x: hidden;
  overflow-y: auto;
  background: var(--bg-primary, #121212);
  color: var(--text-primary, #e0e0e0);
  border-radius: 18px;
  padding: 20px;
  box-shadow: 0 18px 50px rgba(0, 0, 0, 0.35);
  box-sizing: border-box;
  scrollbar-width: none;
  -ms-overflow-style: none;
}

.modal-content::-webkit-scrollbar {
  width: 0;
  height: 0;
  display: none;
}

.modal-close {
  position: absolute;
  top: 10px;
  right: 12px;
  border: none;
  background: transparent;
  color: var(--text-secondary, #aaa);
  font-size: 1.8rem;
  cursor: pointer;
  line-height: 1;
  z-index: 2;
}

.details-layout {
  display: flex;
  flex-direction: column;
  gap: 16px;
  width: 100%;
  max-width: 100%;
  min-width: 0;
  padding-top: 12px;
  box-sizing: border-box;
}

.post-card {
  width: 100%;
  max-width: 100%;
  min-width: 0;
  background: var(--card-bg);
  border: 1px solid var(--border-color);
  border-radius: 18px;
  padding: 24px 26px;
  box-sizing: border-box;
}

.post-card-top {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 1rem;
  margin-bottom: 12px;
}

.post-card-top .post-title {
  margin: 0;
  flex: 1;
  min-width: 0;
}

.comments-section {
  width: 100%;
}

.post-title {
  margin: 0 0 12px;
  color: var(--text-primary);
  font-size: 2.2rem;
  line-height: 1.2;
  word-break: break-word;
}

.post-card-top .post-title {
  margin-bottom: 0;
}

.post-meta {
  display: flex;
  gap: 0.5rem;
  flex-wrap: wrap;
  color: var(--text-secondary, #a0a0a0);
  font-size: 0.95rem;
  margin-bottom: 16px;
}

.author-link {
  color: inherit;
  text-decoration: none;
  font-weight: 600;
}

.author-link:hover {
  color: var(--btn-primary-bg);
  text-decoration: underline;
}

.post-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 16px;
}

.post-tag {
  padding: 0.3rem 0.7rem;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.08);
  font-size: 0.85rem;
}

.post-body {
  line-height: 1.9;
  font-size: 1.04rem;
  color: var(--text-primary, #e0e0e0);
  white-space: pre-line;
  word-break: break-word;
  overflow-wrap: anywhere;
}

.post-actions-row {
  margin-top: 1rem;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  flex-wrap: wrap;
}

.post-comments-toggle {
  display: inline-flex;
  align-items: center;
  gap: 0.55rem;
  border: none;
  background: transparent;
  color: var(--text-secondary);
  cursor: pointer;
  padding: 0.25rem 0;
  font: inherit;
  transition: color 0.2s ease, opacity 0.2s ease;
}

.post-comments-toggle:hover {
  color: var(--text-primary);
}

.post-comments-toggle-icon {
  font-size: 1rem;
  line-height: 1;
}

.post-comments-toggle-text {
  font-size: 0.95rem;
}

.post-comments-toggle-count {
  min-width: 24px;
  height: 24px;
  padding: 0 0.45rem;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: 999px;
  border: 1px solid var(--border-color);
  background: var(--bg-secondary);
  color: var(--text-secondary);
  font-size: 0.82rem;
}

@media (max-width: 768px) {
  .modal-content {
    width: calc(100vw - 20px);
    padding: 14px;
  }

  .post-card {
    padding: 16px;
  }

  .post-title {
    font-size: 1.6rem;
    padding-right: 28px;
  }
}
</style>