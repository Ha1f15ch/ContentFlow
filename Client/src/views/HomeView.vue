<template>
  <div class="home">
    <div v-if="loading" class="home-loading">
      <p>Загрузка...</p>
    </div>

    <div v-else class="home-layout">
      <div class="home-content">
        <PostSectionsTabs
          v-model="viewMode"
          :is-authenticated="authStore.isAuthenticated"
          @update:modelValue="handleViewModeChange"
        />
      
        <div class="posts-area">
          <PostList
            :posts="posts"
            :is-authenticated="authStore.isAuthenticated"
            @open="openPost"
            @reaction-updated="applyPostReaction"
            @visible-change="visiblePostIds = $event"
          />
          <div ref="postsSentinel" class="posts-sentinel" aria-hidden="true"></div>
          <p v-if="isLoadingPosts && posts.length > 0" class="posts-status">
            Загрузка ещё...
          </p>
          <p v-else-if="!hasMorePosts && posts.length > 0" class="posts-status">
            Все посты загружены.
          </p>
        </div>
      </div>
    </div>

    <PostDetailsModal
      v-model="isPostModalOpen"
      :post-id="selectedPostId"
      :target-comment-id="selectedCommentId"
      :is-authenticated="authStore.isAuthenticated"
      @reaction-updated="applyPostReaction"
    />

    <Teleport to="body">
      <button
        v-if="freshPosts.length > 0 && !isPostModalOpen"
        class="fresh-posts-banner"
        type="button"
        @click="applyFreshPosts"
      >
        {{ freshPostsBannerText }}
      </button>
    </Teleport>
  </div>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount, computed, watch, nextTick } from "vue";
import { useRouter, useRoute } from "vue-router";
import { useAuthStore } from "@/features/auth/stores/authStore";
import { usePostFeedUiStore } from "@/features/post/stores/postFeedUiStore";
import { useInfiniteScroll } from "@/shared/composables/useInfiniteScroll";

import PostList from "@/shared/components/PostList.vue";
import PostDetailsModal from "@/features/post/components/PostDetailsModal.vue";
import PostSectionsTabs from "@/features/post/components/PostSectionsTabs.vue";

import { tagService } from "@/features/tag/api/tagService";
import {
  postService,
  POST_STATUS,
} from "@/features/post/api/postService";
import { clientLog } from "@/shared/utils/clientLog.js";

const POSTS_PAGE_SIZE = 5;
const FRESH_POSTS_INTERVAL_MS = 20000;
const POST_STATS_INTERVAL_MS = 12000;

const router = useRouter();
const route = useRoute();
const authStore = useAuthStore();

const postFeedUiStore = usePostFeedUiStore();
const userProfile = ref(null);
const tags = ref([]);
const posts = ref([]);
const loading = ref(true);
const isLoadingPosts = ref(false);
const postsPage = ref(0);
const postsTotalPages = ref(0);
const postsSentinel = ref(null);
const visiblePostIds = ref([]);
const freshPosts = ref([]);
const freshFollowedCount = ref(0);
const acknowledgedTopId = ref(null);

let freshPostsTimer = null;
let postStatsTimer = null;

const viewMode = ref("feed");

const hasMorePosts = computed(() => postsPage.value < postsTotalPages.value);

const canWatchFeedUpdates = computed(() => {
  return (
    viewMode.value === "feed" &&
    !postFeedUiStore.filters.search &&
    !postFeedUiStore.filters.categoryId &&
    !postFeedUiStore.filters.createdFrom
  );
});

const freshPostsBannerText = computed(() => {
  if (freshFollowedCount.value > 0) {
    return "Показать новые посты, сначала от подписок";
  }

  return "Показать новые посты";
});

const selectedPostId = computed(() => {
  const raw = route.query.postId;
  if (!raw) return null;

  const id = Number(raw);
  return Number.isNaN(id) ? null : id;
});

const selectedCommentId = computed(() => {
  const raw = route.query.commentId;
  if (!raw) return null;

  const id = Number(raw);
  return Number.isNaN(id) ? null : id;
});

const isPostModalOpen = computed({
  get: () => !!selectedPostId.value,
  set: async (value) => {
    if (!value) {
      const nextQuery = { ...route.query };
      delete nextQuery.postId;
      delete nextQuery.commentId;

      await router.push({
        path: route.path,
        query: nextQuery,
      });
    }
  },
});

const openPost = async (id) => {
  const nextQuery = {
    ...route.query,
    postId: id,
  };
  delete nextQuery.commentId;

  await router.push({
    path: route.path,
    query: nextQuery,
  });
};

const currentAuthorId = computed(() => {
  return authStore.user?.userId ?? null;
});

function buildPostFilter() {
  const filter = {
    search: postFeedUiStore.filters.search || null,
    categoryId: postFeedUiStore.filters.categoryId,
    createdFrom: postFeedUiStore.filters.createdFrom || null,
    sort: {
      sortBy: postFeedUiStore.filters.sort.sortBy,
      direction: postFeedUiStore.filters.sort.direction,
    },
  };

  if (viewMode.value === "feed") {
    filter.status = POST_STATUS.Published;
  }

  if (viewMode.value === "myPublished") {
    filter.status = POST_STATUS.Published;
    filter.authorId = currentAuthorId.value;
  }

  if (viewMode.value === "myDrafts") {
    filter.status = POST_STATUS.Draft;
    filter.authorId = currentAuthorId.value;
  }

  if (viewMode.value === "myArchived") {
    filter.status = POST_STATUS.Archived;
    filter.authorId = currentAuthorId.value;
  }

  return filter;
}

async function loadPosts({ reset = false } = {}) {
  if (isLoadingPosts.value) return;
  if (!reset && !hasMorePosts.value) return;

  const nextPage = reset ? 1 : postsPage.value + 1;

  isLoadingPosts.value = true;

  try {
    const response = await postService.getPosts({
      page: nextPage,
      pageSize: POSTS_PAGE_SIZE,
      filter: buildPostFilter(),
    });

    clientLog.debug("GET /posts response:", response.data);

    const result = response.data ?? {};
    const items = result.items ?? [];

    if (reset) {
      posts.value = items;
      acknowledgedTopId.value = items[0]?.id ?? null;
      freshPosts.value = [];
      freshFollowedCount.value = 0;
    } else {
      const knownIds = new Set(posts.value.map((post) => post.id));
      posts.value = [...posts.value, ...items.filter((post) => !knownIds.has(post.id))];
    }

    postsPage.value = result.page ?? nextPage;
    postsTotalPages.value = result.totalPages ?? postsTotalPages.value;
  } catch (err) {
    console.error("Ошибка загрузки постов:", err);
  } finally {
    isLoadingPosts.value = false;
  }
}

async function resetAndLoadPosts() {
  posts.value = [];
  postsPage.value = 0;
  postsTotalPages.value = 0;
  await loadPosts({ reset: true });
}

function applyPostReaction(result) {
  const target = posts.value.find((post) => post.id === result.entityId);
  if (!target) return;

  target.likesCount = result.likesCount;
  target.dislikesCount = result.dislikesCount;
  target.currentUserReaction = result.currentUserReaction;
}

function applyPostStats(statsItems) {
  const statsById = new Map(statsItems.map((item) => [item.id, item]));

  posts.value = posts.value.map((post) => {
    const stats = statsById.get(post.id);
    if (!stats) return post;

    return {
      ...post,
      commentCount: stats.commentCount,
      likesCount: stats.likesCount,
      dislikesCount: stats.dislikesCount,
      currentUserReaction: stats.currentUserReaction,
    };
  });
}

async function checkFreshPosts() {
  if (!canWatchFeedUpdates.value || !acknowledgedTopId.value || document.hidden) {
    return;
  }

  try {
    const response = await postService.getFreshPosts({
      afterPostId: acknowledgedTopId.value,
      excludeIds: posts.value.map((post) => post.id),
    });

    const result = response.data ?? {};
    freshPosts.value = Array.isArray(result.items) ? result.items : [];
    freshFollowedCount.value = result.followedCount ?? 0;

    if (freshPosts.value.length === 0 && (result.remainingCount ?? 0) === 0) {
      acknowledgedTopId.value = posts.value[0]?.id ?? acknowledgedTopId.value;
    }
  } catch (err) {
    console.error("Ошибка проверки новых постов:", err);
  }
}

async function applyFreshPosts() {
  if (!freshPosts.value.length) return;

  const knownIds = new Set(posts.value.map((post) => post.id));
  const nextFreshPosts = freshPosts.value.filter((post) => !knownIds.has(post.id));
  posts.value = [...nextFreshPosts, ...posts.value];
  freshPosts.value = [];
  freshFollowedCount.value = 0;

  await nextTick();
  window.scrollTo({ top: 0, behavior: "smooth" });
  checkFreshPosts();
}

async function refreshVisiblePostStats() {
  if (document.hidden) return;

  const ids = visiblePostIds.value.slice(0, 20);
  if (!ids.length) return;

  try {
    const response = await postService.getStats(ids);
    applyPostStats(Array.isArray(response.data) ? response.data : []);
  } catch (err) {
    console.error("Ошибка обновления счётчиков постов:", err);
  }
}

function startFeedWatchers() {
  stopFeedWatchers();
  freshPostsTimer = window.setInterval(checkFreshPosts, FRESH_POSTS_INTERVAL_MS);
  postStatsTimer = window.setInterval(refreshVisiblePostStats, POST_STATS_INTERVAL_MS);
}

function stopFeedWatchers() {
  if (freshPostsTimer) {
    window.clearInterval(freshPostsTimer);
    freshPostsTimer = null;
  }

  if (postStatsTimer) {
    window.clearInterval(postStatsTimer);
    postStatsTimer = null;
  }
}

function handleViewModeChange(mode) {
  viewMode.value = mode;
  resetAndLoadPosts();
}

watch(
  () => postFeedUiStore.applyVersion,
  () => {
    resetAndLoadPosts();
  }
);

useInfiniteScroll({
  sentinelRef: postsSentinel,
  canLoadMore: () => !loading.value && !isLoadingPosts.value && hasMorePosts.value,
  loadMore: () => loadPosts(),
});

onMounted(async () => {
  loading.value = true;

  try {
    const tagsResp = await tagService.getTags({ page: 1, pageSize: 50 });
    const unwrapItems = (data) =>
      Array.isArray(data) ? data : (data?.items ?? []);

    tags.value = unwrapItems(tagsResp.data);

    if (authStore.isAuthenticated) {
      userProfile.value = authStore.user;
    }

    await resetAndLoadPosts();
    startFeedWatchers();
  } catch (err) {
    console.error("Ошибка загрузки данных:", err);
  } finally {
    loading.value = false;
  }
});

onBeforeUnmount(() => {
  stopFeedWatchers();
});
</script>

<style scoped>
.home {
  max-width: 1280px;
  margin: 0 auto;
  padding: 2rem 1.5rem;
  box-sizing: border-box;
}

.home-loading {
  text-align: center;
  padding: 2rem;
}

.home-layout {
  display: flex;
  justify-content: center;
  width: 100%;
}

.home-content {
  width: 760px;
  max-width: 100%;
  display: flex;
  flex-direction: column;
  gap: 1rem;
  box-sizing: border-box;
}

.home-content > * {
  width: 100%;
  box-sizing: border-box;
}

.posts-area {
  width: 100%;
  box-sizing: border-box;
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.fresh-posts-banner {
  position: fixed;
  top: 5.25rem;
  left: 50%;
  transform: translateX(-50%);
  z-index: 1100;
  border: 1px solid var(--btn-primary-bg);
  background: var(--btn-primary-bg);
  color: #fff;
  border-radius: 999px;
  padding: 0.7rem 1.15rem;
  font: inherit;
  font-weight: 600;
  cursor: pointer;
  box-shadow: 0 10px 24px rgba(0, 0, 0, 0.22);
  white-space: nowrap;
}

.posts-sentinel {
  width: 100%;
  height: 1px;
}

.posts-status {
  margin: 0;
  padding: 1rem;
  text-align: center;
  color: var(--text-secondary);
}

@media (max-width: 820px) {
  .home {
    padding: 1rem;
  }

  .home-content {
    width: 100%;
  }

  .fresh-posts-banner {
    top: 4.75rem;
    max-width: calc(100vw - 2rem);
    white-space: normal;
  }
}
</style>